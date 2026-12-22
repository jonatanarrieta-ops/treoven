using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Balance;
using Ledger.Application.Configuracion;
using Ledger.Application.Inicio;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Productos;
using Ledger.Desktop.Shell;
using Ledger.Desktop.Ventas.Vender;
using Ledger.Domain.Ventas;

namespace Ledger.Desktop.Inicio;

public sealed partial class InicioViewModel(
    IServicioDeInicio inicio,
    IServicioDeConfiguracion configuracion,
    IAlmacenDeImagenes imagenes,
    INavegador navegador,
    TimeProvider reloj) : ObservableObject
{
    public const double AltoDelGrafico = 176;

    // Un día con pocas ventas se distingue de uno sin ninguna, aunque otro sea enorme.
    private const double AltoSinVentas = 2;
    private const double AltoMinimoConVentas = 7;

    private const int MaximoPorReponer = 5;

    private readonly TurnoDeConsulta _turnos = new();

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
    public partial string VendidoDelMes { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string MesEnCurso { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<BarraVertical> Barras { get; private set; } = [];

    // Mientras se lee no se sabe si hay ventas: ni el gráfico ni los mensajes de que no hay nada.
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

    public async Task CargarAsync()
    {
        int turno = _turnos.Pedir();
        var negocio = await configuracion.ObtenerAsync();
        var resumen = await inicio.ObtenerAsync();
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        var ahora = reloj.GetLocalNow().DateTime;
        var hoy = DateOnly.FromDateTime(ahora);
        Saludo = $"{SaludoSegunLaHora(ahora.Hour)}, {negocio.NombreNegocio}";
        Fecha = FechasEnTexto.DiaCompleto(hoy, hoy);
        MostrarCifras(resumen, hoy);
        MostrarVentasPorDia(resumen, hoy);
        MostrarPorReponer(resumen.PorReponer);
    }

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
    private void VerProductos() => navegador.IrA(typeof(ProductosPage));

    private void MostrarCifras(ResumenDeInicio resumen, DateOnly hoy)
    {
        VendidoHoy = FormatoMoneda.Formatear(resumen.VendidoHoy);
        VentasDeHoy = resumen.VentasDeHoy == 0 ? "Aún no hay ventas hoy" : Contar(resumen.VentasDeHoy, "venta", "ventas");

        GananciaDelMes = ConSigno(resumen.GananciaDelMes);
        MesConPerdida = resumen.GananciaDelMes < 0;
        string anterior = NombreDelMes(hoy.AddMonths(-1));
        MesAnterior = resumen.GananciaDelMesAnterior is decimal ganancia
            ? $"{char.ToUpper(anterior[0], CultureInfo.CurrentCulture)}{anterior[1..]} completo: {ConSigno(ganancia)}"
            : $"Sin datos de {anterior}";

        PorCobrar = FormatoMoneda.Formatear(resumen.PorCobrar);
        HayVencidos = resumen.ClientesVencidos > 0;
        QuienesDeben = HayVencidos
            ? $"{Contar(resumen.ClientesVencidos, "cliente", "clientes")} con más de {Cartera.DiasDeVencimiento} días"
            : resumen.ClientesQueDeben == 0 ? "Nadie le debe"
            : Contar(resumen.ClientesQueDeben, "cliente debe", "clientes deben");

        VendidoDelMes = FormatoMoneda.Formatear(resumen.VendidoDelMes);
        MesEnCurso = $"En lo que va de {NombreDelMes(hoy)}";
    }

    private void MostrarVentasPorDia(ResumenDeInicio resumen, DateOnly hoy)
    {
        decimal maximo = resumen.UltimosDias.Max(d => d.Monto);
        Barras = [.. resumen.UltimosDias.Select(d => Barra(d, maximo, hoy))];
        SinVentas = !resumen.HayVentas;
        HayGrafico = resumen.HayVentas;
        SinVentasRecientes = resumen.HayVentas && maximo == 0;
    }

    private static BarraVertical Barra(VentasDelDia ventas, decimal maximo, DateOnly hoy) => new(
        ventas.Dia.Day.ToString(CultureInfo.CurrentCulture),
        FechasEnTexto.DiaCompleto(ventas.Dia, hoy),
        FormatoMoneda.Formatear(ventas.Monto),
        ventas.Monto <= 0 ? AltoSinVentas : BarraVertical.Medir(ventas.Monto, maximo, AltoDelGrafico, AltoMinimoConVentas),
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

    // El signo menos y no el guion: en una cifra grande el guion casi no se ve.
    private static string ConSigno(decimal monto) =>
        monto < 0 ? $"−{FormatoMoneda.Formatear(-monto)}" : FormatoMoneda.Formatear(monto);

    private static string NombreDelMes(DateOnly dia) => dia.ToString("MMMM", CultureInfo.CurrentCulture);
}
