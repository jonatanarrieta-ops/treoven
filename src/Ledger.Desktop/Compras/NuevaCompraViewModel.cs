using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Compras;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Productos;
using ProveedorDeCompra = Ledger.Domain.Compras.Proveedor;

namespace Ledger.Desktop.Compras;

// La compra que se está registrando: se busca lo que llegó y se corrigen cantidad y costo en su misma línea.
public sealed partial class NuevaCompraViewModel(
    IServicioDeCompras compras, IServicioDeProductos productos, IAlmacenDeImagenes imagenes, TimeProvider reloj) : ObservableObject
{
    private IReadOnlyList<ProductoPorComprar> _todos = [];

    public event EventHandler? Registrada;

    // La que se acaba de agregar, la que ya estaba o la que no deja guardar: el cursor va a ella.
    public event EventHandler<LineaPorComprar>? LineaPorEnfocar;

    // El dato que no deja guardar o, si no se guardó por otra cosa, desde dónde seguir.
    public event EventHandler<CampoDeCompra>? CampoPorEnfocar;

    public Aviso Aviso { get; } = new();

    public ObservableCollection<string> Proveedores { get; } = [];

    public ObservableCollection<LineaPorComprar> Lineas { get; } = [];

    // Lo que se escribe en el buscador.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Buscando), nameof(InvitaABuscar))]
    public partial string Texto { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SinResultados))]
    public partial IReadOnlyList<ProductoPorComprar> Resultados { get; private set; } = [];

    [ObservableProperty]
    public partial string Proveedor { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Contacto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime? Fecha { get; set; }

    // Envío y otros cargos, tal como están escritos. Vacío es que no hubo.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErrorDeCargos), nameof(ValorDeCargos), nameof(Total))]
    public partial string Cargos { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Nota { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool Guardando { get; private set; }

    // Nulo mientras no se haya guardado.
    public int? NumeroRegistrado { get; private set; }

    public bool Buscando => !string.IsNullOrWhiteSpace(Texto);

    public bool SinResultados => Resultados.Count == 0;

    public bool SinLineas => Lineas.Count == 0;

    public bool InvitaABuscar => SinLineas && !Buscando;

    public string MensajeSinLineas =>
        _todos.Count == 0
            ? "Todavía no hay productos. Agréguelos primero en Productos."
            : "Busque cada producto que llegó para agregarlo.";

    public string Unidades => GrupoDeBodega.EnUnidades(Lineas.Sum(l => l.Cantidad));

    public string Subtotal => FormatoMoneda.Formatear(SumaDeLineas);

    public string ValorDeCargos => FormatoMoneda.Formatear(LeerCargos() ?? 0m);

    public string Total => FormatoMoneda.Formatear(SumaDeLineas + (LeerCargos() ?? 0m));

    public string? ErrorDeCargos =>
        LeerCargos() is null ? "Escriba los cargos como un valor, por ejemplo 12.000, o déjelos vacíos." : null;

    // Nula si no hay líneas: no se pierde nada.
    public string? AdvertenciaAlCerrar =>
        SinLineas || NumeroRegistrado is not null ? null : "¿Descartar esta compra? Lo que ya puso no se guardará.";

    private decimal SumaDeLineas => Lineas.Sum(l => l.Subtotal);

    public async Task CargarAsync()
    {
        Fecha = reloj.GetLocalNow().Date;
        Proveedores.Reemplazar((await compras.ListarProveedoresAsync()).Select(p => p.Nombre));
        _todos =
        [
            .. (await productos.ListarActivosAsync()).Select(p =>
                new ProductoPorComprar(p, FotoDeMuestra.De(new ProductoDeMuestra(p.Nombre, p.ImagenId), imagenes))),
        ];
        OnPropertyChanged(nameof(MensajeSinLineas));
    }

    // Guardar con la fecha de antes sería guardar otra cosa que la que se escribió.
    public void AvisarFechaNoEntendida()
    {
        Fecha = null;
        Aviso.MostrarError("La fecha no se entendió. Escríbala como 15/01/2027 o elíjala en el calendario.");
    }

    // Están todos en memoria: Enter puede llegar pegado a la última letra, como lo manda un lector de barras.
    partial void OnTextoChanged(string value) => Resultados = Buscando
        ? [.. _todos.Where(p => BusquedaDeProductos.Coincide(p.Producto, value))
            .OrderByDescending(p => BusquedaDeProductos.EsSuCodigo(p.Producto, value))]
        : [];

    partial void OnProveedorChanged(string value) => Aviso.Ocultar();

    partial void OnFechaChanged(DateTime? value) => Aviso.Ocultar();

    partial void OnCargosChanged(string value) => Aviso.Ocultar();

    [RelayCommand]
    private void AgregarPrimero() => Agregar(Resultados.Count == 0 ? null : Resultados[0]);

    // Un producto va en una sola línea: si ya está, se vuelve a ella.
    [RelayCommand]
    private void Agregar(ProductoPorComprar? producto)
    {
        if (producto is null)
        {
            return;
        }

        Texto = string.Empty;
        var linea = Lineas.FirstOrDefault(l => l.Producto.Producto.Id == producto.Producto.Id);
        if (linea is null)
        {
            linea = new LineaPorComprar(producto);
            linea.PropertyChanged += AlCambiarUnaLinea;
            Lineas.Add(linea);
            AvisarCambioDeLineas();
        }

        LineaPorEnfocar?.Invoke(this, linea);
    }

    [RelayCommand]
    private void Quitar(LineaPorComprar? linea)
    {
        if (linea is not null && Lineas.Remove(linea))
        {
            linea.PropertyChanged -= AlCambiarUnaLinea;
            AvisarCambioDeLineas();
        }
    }

    // Con ejecuciones a la vez, el botón ya sirve cuando se le devuelve el cursor. La segunda la detiene Guardando.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task GuardarAsync()
    {
        // El segundo toque de un doble clic, mientras se guarda o recién guardada.
        if (Guardando || NumeroRegistrado is not null || !SePuedeGuardar())
        {
            return;
        }

        Guardando = true;
        try
        {
            var resultado = await compras.RegistrarAsync(new NuevaCompra(
                Proveedor, Contacto, DateOnly.FromDateTime(Fecha!.Value), Nota, LeerCargos()!.Value,
                [.. Lineas.Select(l => new LineaNueva(l.Producto.Producto.Id, l.Cantidad, l.Costo))]));
            if (!resultado.EsExitoso)
            {
                Aviso.MostrarError(resultado.Error!);
                return;
            }

            NumeroRegistrado = resultado.Valor.Numero;
        }
        finally
        {
            Guardando = false;
            if (NumeroRegistrado is null)
            {
                CampoPorEnfocar?.Invoke(this, SinLineas ? CampoDeCompra.Buscador : CampoDeCompra.Guardar);
            }
        }

        Registrada?.Invoke(this, EventArgs.Empty);
    }

    // Lo que se puede señalar en su campo. Lo demás lo revisa el dominio al registrar.
    private bool SePuedeGuardar()
    {
        if (Lineas.FirstOrDefault(l => l.Error is not null) is { } mala)
        {
            Aviso.MostrarError(TextoDeLinea.Senalar(mala.Producto.Producto.Nombre, mala.Error!));
            LineaPorEnfocar?.Invoke(this, mala);
            return false;
        }

        var (campo, error) =
            ProveedorDeCompra.Crear(Proveedor, Contacto).Error is { } delProveedor ? (CampoDeCompra.Proveedor, delProveedor)
            : Fecha is null ? (CampoDeCompra.Fecha, "Elija la fecha de la compra.")
            : (CampoDeCompra.Cargos, ErrorDeCargos);
        if (error is null)
        {
            return true;
        }

        Aviso.MostrarError(error);
        CampoPorEnfocar?.Invoke(this, campo);
        return false;
    }

    private decimal? LeerCargos() => string.IsNullOrWhiteSpace(Cargos) ? 0m : TextoDeLinea.LeerValor(Cargos);

    // Todo lo que cambia una línea cambia o vuelve a anunciar su subtotal.
    private void AlCambiarUnaLinea(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LineaPorComprar.Subtotal))
        {
            AvisarCambioDeLineas();
        }
    }

    private void AvisarCambioDeLineas()
    {
        Aviso.Ocultar();
        OnPropertyChanged(nameof(InvitaABuscar));
        OnPropertyChanged(nameof(Unidades));
        OnPropertyChanged(nameof(Subtotal));
        OnPropertyChanged(nameof(Total));
    }
}
