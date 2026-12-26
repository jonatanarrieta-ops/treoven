using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ivranoq.Application.Productos;
using Ivranoq.Application.Ventas;
using Ivranoq.Desktop.Caja;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Ventas.Recibos;
using Microsoft.Extensions.Logging;

namespace Ivranoq.Desktop.Ventas.Vender;

public sealed partial class VenderViewModel : ObservableObject
{
    private readonly IServicioDeVentas _ventas;
    private readonly IServicioDeProductos _productos;
    private readonly IAlmacenDeImagenes _imagenes;
    private readonly IVentanasDeCaja _caja;
    private readonly ILogger<VenderViewModel> _logger;
    private readonly TurnoDeConsulta _turno = new();
    private readonly CategoriasDeLaVitrina _categorias;
    private IReadOnlyList<ProductoEnVitrina> _todos = [];
    private bool _leidos;
    private bool _buscoMientrasCobraba;

    // Lo que se lee de fondo cambia las líneas, pero no debe quitar un error que todavía no se ha leído.
    private bool _releyendo;

    public VenderViewModel(
        IServicioDeVentas ventas,
        IServicioDeProductos productos,
        IAlmacenDeImagenes imagenes,
        IVentanasDeCaja caja,
        ReciboViewModel recibo,
        ILogger<VenderViewModel> logger)
    {
        _ventas = ventas;
        _productos = productos;
        _imagenes = imagenes;
        _caja = caja;
        Recibo = recibo;
        _logger = logger;
        _categorias = new CategoriasDeLaVitrina(Filtrar);
        Carrito.Cambio += (_, _) => AlCambiarElCarrito();
        Carrito.CambioRechazado += (_, _) => AvisarQueEspere();
    }

    public event EventHandler? VentaRegistrada;

    public Aviso Aviso { get; } = new();

    public CarritoViewModel Carrito { get; } = new();

    public CobroViewModel Cobro { get; } = new();

    public ReciboViewModel Recibo { get; }

    public ObservableCollection<OpcionDeFiltro<Guid?>> Categorias => _categorias.Opciones;

    [ObservableProperty]
    public partial IReadOnlyList<ProductoEnVitrina> Productos { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayCobrada))]
    public partial VentaCobrada? Cobrada { get; private set; }

    [ObservableProperty]
    public partial string Texto { get; set; } = string.Empty;

    public bool SinProductos => _leidos && Productos.Count == 0;

    public string MensajeSinProductos =>
        _todos.Count == 0 ? "Todavía no hay productos para vender. Agréguelos en Productos."
        : Texto.Trim().Length == 0 ? "No hay productos en esta categoría."
        : "Ningún producto disponible con esa búsqueda.";

    public bool HayCobrada => Cobrada is not null;

    public bool SinLineas => Carrito.Lineas.Count == 0;

    public string? AdvertenciaAlCerrar =>
        SinLineas ? null : "Hay una venta sin cobrar en Vender. Si cierra ahora, se pierde.";

    public async Task CargarAsync()
    {
        Aviso.Ocultar();
        Texto = string.Empty;
        await RefrescarAsync(_turno.Pedir());
    }

    // Se olvida al salir de la pantalla y no al volver. Si se salió antes de que terminara de guardar, nadie la ha
    // visto todavía.
    public void OlvidarLoCobrado()
    {
        Cobrada = null;
        Recibo.Olvidar();
    }

    partial void OnTextoChanged(string value)
    {
        _buscoMientrasCobraba = Carrito.Cobrando;
        Filtrar();
    }

    [RelayCommand]
    private void Agregar(ProductoEnVitrina? producto)
    {
        if (producto is null)
        {
            return;
        }

        if (Carrito.Cobrando)
        {
            AvisarQueEspere();
            return;
        }

        var resultado = Carrito.Agregar(producto);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
        }
    }

    // Un lector de barras escribe el código completo, que manda sobre los que solo lo contienen y sobre la categoría elegida.
    [RelayCommand]
    private void AgregarBuscado()
    {
        if (string.IsNullOrWhiteSpace(Texto))
        {
            return;
        }

        if (Carrito.Cobrando)
        {
            _buscoMientrasCobraba = true;
            AvisarQueEspere();
            return;
        }

        var elegido = _todos.FirstOrDefault(p => BusquedaDeProductos.EsSuCodigo(p.Producto, Texto))
            ?? (Productos.Count == 1 ? Productos[0] : null);
        if (elegido is not null)
        {
            Agregar(elegido);
            Texto = string.Empty;
        }
    }

    [RelayCommand]
    private void Vaciar()
    {
        if (Carrito.Cobrando)
        {
            AvisarQueEspere();
            return;
        }

        EmpezarOtra();
    }

    // Sin limpiar el cobro, el cliente o el crédito de la venta descartada quedarían puestos para la siguiente.
    private void EmpezarOtra()
    {
        Carrito.VaciarCommand.Execute(null);
        Cobro.Limpiar();
    }

    // Sin AllowConcurrentExecutions el botón se apaga mientras corre y pierde el foco del teclado.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task CobrarAsync()
    {
        // Si se presiona F12 otra vez tras vender, pedir productos haría creer que la venta falló.
        if (Carrito.Cobrando || HayCobrada)
        {
            return;
        }

        VentaRegistrada? guardada = null;
        (Carrito.Cobrando, _buscoMientrasCobraba) = (true, false);
        try
        {
            if (Armar() is { } venta && await _caja.PreguntarPorLaCajaAsync(() => RevisarAsync(venta)) == AntesDeCobrar.Cobrar)
            {
                guardada = await RegistrarAsync(venta);
            }
        }
        finally
        {
            Carrito.Cobrando = false;
            if (Aviso.Mensaje == MensajesDeVenta.EspereAQueSeGuarde)
            {
                Aviso.Ocultar();
            }
        }

        // Aquí ya se puede cobrar otra vez, para que la venta siguiente no espere a estas lecturas.
        if (guardada is not null)
        {
            var recibo = Recibo.MostrarAsync(guardada.Id, pagoId: null, $"Recibo N° {guardada.Numero}", "Si el cliente lo pide");
            await Task.WhenAll(recibo, ReleerAsync(guardada.Numero));
        }
    }

    private NuevaVenta? Armar()
    {
        var lineas = Carrito.LineasParaCobrar();
        if (!lineas.EsExitoso)
        {
            Aviso.MostrarError(lineas.Error!);
            return null;
        }

        var datos = Cobro.Armar(lineas.Valor);
        if (!datos.EsExitoso)
        {
            Aviso.MostrarError(datos.Error!);
            return null;
        }

        // El error anterior ya se corrigió. Si se cancela el cobro, no puede quedar como la razón.
        Aviso.Ocultar();
        return datos.Valor;
    }

    // Va antes de ofrecer abrir la caja. Si la venta no se pudiera registrar, la caja quedaría abierta sin haber vendido.
    private async Task<bool> RevisarAsync(NuevaVenta venta)
    {
        var revision = await _ventas.RevisarAsync(venta);
        if (!revision.EsExitoso)
        {
            Aviso.MostrarError(revision.Error!);
        }

        return revision.EsExitoso;
    }

    private async Task<VentaRegistrada?> RegistrarAsync(NuevaVenta venta)
    {
        string? metodo = Cobro.MetodosPago.FirstOrDefault(m => m.Id == venta.MetodoPagoId)?.Nombre;
        var resultado = await _ventas.RegistrarAsync(venta);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return null;
        }

        // La venta ya está guardada. Se limpia antes de releer para que un error al leer no deje cobrarla dos veces.
        var cobrada = VentaCobrada.De(resultado.Valor.Numero, venta, metodo);
        EmpezarOtra();
        Aviso.Ocultar();
        if (!_buscoMientrasCobraba)
        {
            Texto = string.Empty;
        }

        Cobrada = cobrada;
        VentaRegistrada?.Invoke(this, EventArgs.Empty);
        return resultado.Valor;
    }

    // El error general, justo después de cobrar, haría creer que la venta no se guardó. El aviso dice cuál, porque la
    // siguiente ya pudo empezar.
    private async Task ReleerAsync(int numero)
    {
        int turno = _turno.Pedir();
        try
        {
            await RefrescarAsync(turno);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            LogSinReleer(_logger, ex);
            if (_turno.EsVigente(turno) && !Aviso.HayError)
            {
                Aviso.MostrarAdvertencia(
                    $"La venta N° {numero} sí quedó guardada, pero no se pudieron volver a leer los productos. "
                    + "Para ver cuántos quedan, salga de Vender y vuelva a entrar.");
            }
        }
    }

    private async Task RefrescarAsync(int turno)
    {
        var opciones = await _ventas.ObtenerOpcionesAsync();
        var categorias = await _productos.ListarCategoriasAsync();
        var vigentes = await _productos.ListarActivosAsync();
        if (!_turno.EsVigente(turno))
        {
            return;
        }

        _todos = [.. vigentes.Select(p => new ProductoEnVitrina(p, p.ImagenId is null ? null : _imagenes.RutaDetalle(p.ImagenId)))];
        _leidos = true;
        Cobro.MostrarOpciones(opciones);
        _releyendo = true;
        try
        {
            Carrito.ActualizarProductos(_todos);
        }
        finally
        {
            _releyendo = false;
        }

        _categorias.Mostrar(categorias);
        Filtrar();
    }

    private void Filtrar()
    {
        string? categoria = _categorias.Elegida;
        var encontrados = BusquedaDeProductos.Buscar(
            _todos.Where(p => categoria is null || p.Producto.Categoria == categoria), p => p.Producto, Texto);

        // Cambiar la lista, aunque sea por otra igual, dibuja otra vez todas las fichas.
        if (!encontrados.SequenceEqual(Productos))
        {
            Productos = encontrados;
        }

        // También dependen de si ya se leyó y de la búsqueda, que cambian sin que cambie la lista.
        OnPropertyChanged(nameof(SinProductos));
        OnPropertyChanged(nameof(MensajeSinProductos));
    }

    private void AvisarQueEspere() => Aviso.MostrarAdvertencia(MensajesDeVenta.EspereAQueSeGuarde);

    private void AlCambiarElCarrito()
    {
        Cobro.MostrarTotal(Carrito.Total);
        OnPropertyChanged(nameof(SinLineas));
        if (!_releyendo && !Carrito.Cobrando)
        {
            Aviso.Ocultar();
        }

        if (HayCobrada && !SinLineas)
        {
            OlvidarLoCobrado();
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "La venta se guardó, pero no se pudieron volver a leer los productos")]
    private static partial void LogSinReleer(ILogger logger, Exception excepcion);
}
