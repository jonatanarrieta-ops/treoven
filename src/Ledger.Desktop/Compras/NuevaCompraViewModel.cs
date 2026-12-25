using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Compras;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using ProveedorDeCompra = Ledger.Domain.Compras.Proveedor;

namespace Ledger.Desktop.Compras;

public sealed partial class NuevaCompraViewModel(
    IServicioDeCompras compras, IServicioDeProductos productos, IAlmacenDeImagenes imagenes, TimeProvider reloj) : ObservableObject
{
    private IReadOnlyList<ProductoPorComprar> _todos = [];

    public event EventHandler? Registrada;

    public event EventHandler<LineaPorComprar>? LineaPorEnfocar;

    public event EventHandler<CampoDeCompra>? CampoPorEnfocar;

    public Aviso Aviso { get; } = new();

    public ObservableCollection<string> Proveedores { get; } = [];

    public ObservableCollection<LineaPorComprar> Lineas { get; } = [];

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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErrorDeCargos), nameof(ValorDeCargos), nameof(Total))]
    public partial string Cargos { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Nota { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool Guardando { get; private set; }

    public int? NumeroRegistrado { get; private set; }

    public bool Buscando => !string.IsNullOrWhiteSpace(Texto);

    public bool SinResultados => Resultados.Count == 0;

    public bool SinLineas => Lineas.Count == 0;

    public bool InvitaABuscar => SinLineas && !Buscando;

    public string MensajeSinLineas =>
        _todos.Count == 0
            ? "Todavía no hay productos. Agréguelos primero en Productos."
            : "Busque cada producto que llegó para agregarlo.";

    public string Unidades => CantidadEnTexto.EnUnidades(Lineas.Sum(l => l.Cantidad));

    public string Subtotal => FormatoMoneda.Formatear(SumaDeLineas);

    public string ValorDeCargos => FormatoMoneda.Formatear(LeerCargos() ?? 0m);

    public string Total => FormatoMoneda.Formatear(SumaDeLineas + (LeerCargos() ?? 0m));

    public string? ErrorDeCargos =>
        LeerCargos() is null ? "Escriba los cargos como un valor, por ejemplo 12.000, o déjelos vacíos." : null;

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

    // Con la fecha de antes se guardaría una que nadie escribió.
    public void AvisarFechaNoEntendida()
    {
        Fecha = null;
        Aviso.MostrarError(FechasEnTexto.NoEntendida);
    }

    // Sin espera, porque Enter puede llegar pegado a la última letra, como lo manda un lector de barras.
    partial void OnTextoChanged(string value) => Resultados = Buscando
        ? BusquedaDeProductos.Buscar(_todos, p => p.Producto, value)
        : [];

    partial void OnProveedorChanged(string value) => Aviso.Ocultar();

    partial void OnFechaChanged(DateTime? value) => Aviso.Ocultar();

    partial void OnCargosChanged(string value) => Aviso.Ocultar();

    [RelayCommand]
    private void AgregarPrimero() => Agregar(Resultados.Count == 0 ? null : Resultados[0]);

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

    // Con ejecuciones a la vez, el botón ya sirve cuando se le devuelve el cursor.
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
