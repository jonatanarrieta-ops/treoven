using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Treoven.Application.Productos;
using Treoven.Application.Ventas;
using Treoven.Desktop.Common;
using Treoven.Domain.Common;
using Treoven.Domain.Ventas;

namespace Treoven.Desktop.Ventas.Lista;

public sealed record ComisionEscrita(bool Aplicar, string Porcentaje);

public sealed partial class CorreccionDeVentaViewModel : ClienteDeLaVentaViewModel
{
    private DatosDeVentaEditados _datosGuardados = new(null, null, Guid.Empty, null, null);
    private ComisionEscrita _comisionGuardada = new(false, string.Empty);
    private IReadOnlyList<CanalResumen> _canalesActivos = [];
    private CanalResumen? _canalDeLaVenta;
    private bool _fechaNoEntendida;

    public ObservableCollection<CanalResumen> Canales { get; } = [];

    public ObservableCollection<OpcionDeLista> MetodosPago { get; } = [];

    [ObservableProperty]
    public partial bool EsCredito { get; private set; }

    [ObservableProperty]
    public partial CanalResumen? Canal { get; set; }

    // Queda nulo si el método de la venta ya no se usa en el negocio, y se conserva el que tenía mientras no se elija otro.
    [ObservableProperty]
    public partial OpcionDeLista? MetodoContado { get; set; }

    [ObservableProperty]
    public partial DateTime? FechaAcordada { get; set; }

    [ObservableProperty]
    public partial bool AplicarComision { get; set; }

    [ObservableProperty]
    public partial string Comision { get; set; } = string.Empty;

    public ComisionEscrita ComisionEnPantalla => new(AplicarComision, Comision);

    public bool TieneCambios => CambiaronLosDatos() || ComisionEnPantalla != _comisionGuardada;

    // Las listas de la pantalla sueltan lo elegido al vaciarse, así que se guarda antes y se repone después.
    public void MostrarOpciones(OpcionesDeVenta opciones)
    {
        ArgumentNullException.ThrowIfNull(opciones);

        var canal = Canal?.Id;
        var metodo = MetodoContado?.Id;
        _canalesActivos = opciones.Canales;
        MostrarCanales();
        MetodosPago.Reemplazar(opciones.MetodosPago);

        // Si al cliente le cambiaron el nombre, eso no es corregir la venta.
        bool esElDeLaVenta = Cliente == _datosGuardados.Cliente;
        ReemplazarClientes(opciones.Clientes);
        if (esElDeLaVenta)
        {
            _datosGuardados = _datosGuardados with { Cliente = Cliente };
        }

        ElegirCanalYMetodo(canal, metodo);
    }

    public void Empezar(VentaDetalle venta)
    {
        ArgumentNullException.ThrowIfNull(venta);

        EsCredito = venta.Condicion == CondicionDePago.Credito;
        EmpezarConCliente(venta.Cliente ?? string.Empty);
        _canalDeLaVenta = new CanalResumen(venta.CanalId, venta.Canal, EsVirtual: false);
        MostrarCanales();
        ElegirCanalYMetodo(venta.CanalId, venta.Pagos.FirstOrDefault(p => !p.Anulado)?.MetodoId);
        FechaAcordada = venta.FechaAcordada?.ToDateTime(TimeOnly.MinValue);
        _fechaNoEntendida = false;
        AplicarComision = venta.PorcentajeComision > 0;
        Comision = AplicarComision ? venta.PorcentajeComision.ToString("0.##", CultureInfo.CurrentCulture) : string.Empty;
        _datosGuardados = Datos();
        AnotarComisionGuardada(ComisionEnPantalla);
    }

    public void AnotarDatosGuardados(DatosDeVentaEditados enviados)
    {
        ArgumentNullException.ThrowIfNull(enviados);
        _datosGuardados = enviados;
        AnotarContactoGuardado(enviados.Cliente, enviados.Contacto);
    }

    public void AnotarComisionGuardada(ComisionEscrita enviada) => _comisionGuardada = enviada;

    public void AvisarFechaNoEntendida() => _fechaNoEntendida = true;

    public Resultado<DatosDeVentaEditados> ArmarDatos()
    {
        if (Canal is null)
        {
            return Resultado.Fallo<DatosDeVentaEditados>(ServicioDeVentas.FaltaElCanal);
        }

        if (EsCredito && _fechaNoEntendida)
        {
            _fechaNoEntendida = false;
            return Resultado.Fallo<DatosDeVentaEditados>(MensajesDeVenta.FechaNoEntendida);
        }

        return Resultado.Exito(Datos());
    }

    public Resultado<decimal?> ArmarComision()
    {
        if (!AplicarComision)
        {
            return Resultado.Exito<decimal?>(null);
        }

        return FormatoPorcentaje.TryInterpretar(Comision, out decimal porcentaje)
            ? Resultado.Exito<decimal?>(porcentaje)
            : Resultado.Fallo<decimal?>(MensajesDeVenta.ComisionNoEntendida);
    }

    partial void OnFechaAcordadaChanged(DateTime? value) => _fechaNoEntendida = false;

    private DatosDeVentaEditados Datos() => new(
        Cliente,
        Contacto,
        Canal?.Id ?? Guid.Empty,
        EsCredito ? null : MetodoContado?.Id,
        EsCredito && FechaAcordada is { } fecha ? DateOnly.FromDateTime(fecha) : null,
        PideBorrarContacto);

    // El contacto que propone el programa no cuenta como un cambio.
    private bool CambiaronLosDatos()
    {
        var datos = Datos();
        return datos with
        {
            Contacto = CambioElContacto ? datos.Contacto : _datosGuardados.Contacto,
            BorrarContacto = _datosGuardados.BorrarContacto,
        } != _datosGuardados;
    }

    // Un canal desactivado se sigue ofreciendo en la venta que ya lo tenía, para no obligar a cambiárselo.
    private void MostrarCanales() =>
        Canales.Reemplazar(_canalDeLaVenta is { } propio && _canalesActivos.All(c => c.Id != propio.Id)
            ? [.. _canalesActivos, propio]
            : _canalesActivos);

    private void ElegirCanalYMetodo(Guid? canal, Guid? metodo)
    {
        Canal = Canales.FirstOrDefault(c => c.Id == canal);
        MetodoContado = MetodosPago.FirstOrDefault(m => m.Id == metodo);
    }
}
