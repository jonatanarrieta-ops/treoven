using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ivranoq.Application.Balance;
using Ivranoq.Application.Caja;
using Ivranoq.Application.Common;
using Ivranoq.Application.Configuracion;
using Ivranoq.Application.Inicio;
using Ivranoq.Application.Productos;
using Ivranoq.Desktop.Caja;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Gastos;
using Ivranoq.Desktop.Productos;
using Ivranoq.Desktop.Shell;
using Ivranoq.Desktop.Ventas.Vender;
using Ivranoq.Domain.Ventas;
using Microsoft.Extensions.Logging;

namespace Ivranoq.Desktop.Inicio;

public sealed partial class InicioViewModel(
    IServicioDeInicio inicio,
    IServicioDeCaja caja,
    IServicioDeConfiguracion configuracion,
    IAlmacenDeImagenes imagenes,
    INavegador navegador,
    GastoPorRegistrar gastoPorRegistrar,
    TimeProvider reloj,
    ILogger<InicioViewModel> logger) : ObservableObject
{
    // Un día con pocas ventas tiene que distinguirse de uno sin ninguna, aunque otro sea enorme.
    private const double AltoSinVentas = 2;
    private const double AltoMinimoConVentas = 7;

    private const int MaximoPorReponer = 5;

    private readonly TurnoDeConsulta _turnos = new();
    private DateOnly? _diaLeido;

    [ObservableProperty]
    public partial string Saludo { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Fecha { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string VendidoHoy { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string VentasDeHoy { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string GananciaDelMes { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool MesConPerdida { get; private set; }

    [ObservableProperty]
    public partial string MesAnterior { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string PorCobrar { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string QuienesDeben { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool HayVencidos { get; private set; }

    [ObservableProperty]
    public partial CajaAhora? EnCaja { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<BarraVertical> Barras { get; private set; } = [];

    [ObservableProperty]
    public partial bool HayGrafico { get; private set; }

    [ObservableProperty]
    public partial bool SinVentas { get; private set; }

    [ObservableProperty]
    public partial bool SinVentasRecientes { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<FilaPorReponer> PorReponer { get; private set; } = [];

    [ObservableProperty]
    public partial string CuantosPorReponer { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool NadaPorReponer { get; private set; }

    private DateOnly Hoy => DateOnly.FromDateTime(reloj.GetLocalNow().Date);

    public async Task CargarAsync()
    {
        int turno = _turnos.Pedir();
        var hoy = Hoy;
        var negocio = await configuracion.ObtenerAsync();
        var resumen = await inicio.ObtenerAsync();
        var enCaja = await LeerLaCajaAsync();
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        _diaLeido = hoy;
        Saludo = $"{SaludoSegunLaHora(reloj.GetLocalNow().Hour)}, {negocio.NombreNegocio}";
        Fecha = FechasEnTexto.DiaCompleto(resumen.Hoy, resumen.Hoy);
        MostrarCifras(resumen);
        EnCaja = enCaja;
        MostrarVentasPorDia(resumen);
        MostrarPorReponer(resumen.PorReponer);
    }

    public Task RevisarElDiaAsync() => _diaLeido is null || _diaLeido == Hoy ? Task.CompletedTask : CargarAsync();

    public static string SaludoSegunLaHora(int hora) => hora switch
    {
        < 5 => "Buenas noches",
        < 12 => "Buenos días",
        < 19 => "Buenas tardes",
        _ => "Buenas noches",
    };

    [RelayCommand]
    private void NuevaVenta() => navegador.IrA(typeof(VenderPage));

    [RelayCommand]
    private void RegistrarGasto()
    {
        gastoPorRegistrar.Pedir();
        navegador.IrA(typeof(GastosPage));
    }

    [RelayCommand]
    private void VerCaja() => navegador.IrA(typeof(CajaPage));

    [RelayCommand]
    private void VerProductos() => navegador.IrA(typeof(ProductosPage));

    // Una falla de la caja no debe esconder las demás cifras.
    private async Task<CajaAhora> LeerLaCajaAsync()
    {
        try
        {
            return CajaAhora.De(await caja.ObtenerAsync());
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            LogCajaIlegible(logger, ex);
            return CajaAhora.SinLeer;
        }
    }

    private void MostrarCifras(ResumenDeInicio resumen)
    {
        VendidoHoy = FormatoMoneda.FormatearPromedio(resumen.VendidoHoy);
        VentasDeHoy = resumen.VentasDeHoy == 0 ? "Aún no hay ventas hoy" : Contar(resumen.VentasDeHoy, "venta", "ventas");

        GananciaDelMes = FormatoMoneda.Formatear(resumen.GananciaDelMes);
        MesConPerdida = resumen.GananciaDelMes < 0;
        string anterior = FechasEnTexto.NombreDelMes(resumen.Hoy.AddMonths(-1));
        MesAnterior = resumen.GananciaDelMesAnterior is decimal ganancia
            ? $"{PrimeraLetra.EnMayuscula(anterior)} completo: {FormatoMoneda.Formatear(ganancia)}"
            : $"Sin datos de {anterior}";

        PorCobrar = FormatoMoneda.FormatearPromedio(resumen.PorCobrar);
        HayVencidos = resumen.ClientesVencidos > 0;
        QuienesDeben = HayVencidos
            ? $"{Contar(resumen.ClientesVencidos, "cliente", "clientes")} con más de {Cartera.DiasDeVencimiento} días"
            : resumen.ClientesQueDeben == 0 ? "Nadie le debe"
            : Contar(resumen.ClientesQueDeben, "cliente debe", "clientes deben");
    }

    private void MostrarVentasPorDia(ResumenDeInicio resumen)
    {
        decimal maximo = resumen.UltimosDias.Max(d => d.Monto);
        Barras = [.. resumen.UltimosDias.Select(d => Barra(d, maximo, resumen.Hoy))];
        SinVentas = !resumen.HayVentas;
        HayGrafico = resumen.HayVentas;
        SinVentasRecientes = resumen.HayVentas && maximo == 0;
    }

    private static BarraVertical Barra(VentasDelDia ventas, decimal maximo, DateOnly hoy) => new(
        ventas.Dia.Day.ToString(CultureInfo.CurrentCulture),
        FechasEnTexto.DiaCompleto(ventas.Dia, hoy),
        FormatoMoneda.FormatearPromedio(ventas.Monto),
        ventas.Monto <= 0 ? 0 : (double)(ventas.Monto / maximo),
        ventas.Monto <= 0 ? AltoSinVentas : AltoMinimoConVentas,
        Tenue: ventas.Dia != hoy);

    private void MostrarPorReponer(IReadOnlyList<ProductoPorReponer> productos)
    {
        PorReponer = [.. productos
            .Take(MaximoPorReponer)
            .Select(p => FilaPorReponer.De(p, p.ImagenId is null ? null : imagenes.RutaMiniatura(p.ImagenId)))];
        CuantosPorReponer = Contar(productos.Count, "producto", "productos");
        NadaPorReponer = productos.Count == 0;
    }

    private static string Contar(int cuantos, string uno, string varios) => $"{cuantos} {(cuantos == 1 ? uno : varios)}";

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo leer la caja; Inicio muestra las demás cifras")]
    private static partial void LogCajaIlegible(ILogger logger, Exception excepcion);
}
