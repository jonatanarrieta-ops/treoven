using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Balance;
using Ledger.Application.Configuracion;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Balance;
using Ledger.Desktop.Common;
using Ledger.Desktop.Gastos;
using Ledger.Desktop.Productos;
using Ledger.Desktop.Shell;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Clientes;
using Ledger.Desktop.Ventas.Lista;
using Ledger.Desktop.Ventas.Vender;

namespace Ledger.Desktop.Inicio;

public sealed record VentaReciente(Guid Id, int Numero, string Hora, string Cliente, string Productos, string Total, EstadoVenta Estado);

public sealed record ClienteQueDebe(string Nombre, string Debe);

public sealed record ProductoPorReponer(string Nombre, string Stock, bool Agotado);

public sealed partial class InicioViewModel(
    IServicioDeConfiguracion configuracion,
    IServicioDeConsultaDeVentas ventas,
    IServicioDeClientes clientes,
    IServicioDeProductos productos,
    IServicioDeBalance balance,
    INavegador navegador,
    VentaPorAbrir ventaPorAbrir,
    TimeProvider reloj) : ObservableObject
{
    private const int MaximoPorLista = 5;

    private const int DiasDeVentasRecientes = 30;

    public ObservableCollection<VentaReciente> UltimasVentas { get; } = [];

    public ObservableCollection<ClienteQueDebe> QuienesDeben { get; } = [];

    public ObservableCollection<ProductoPorReponer> PorReponer { get; } = [];

    [ObservableProperty]
    public partial string Saludo { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Fecha { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string VendidoHoy { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string VentasDeHoy { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string VendidoDelMes { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string GananciaDelMes { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool MesConPerdida { get; set; }

    [ObservableProperty]
    public partial string PorCobrar { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ClientesQueDeben { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ProductosPorReponer { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HayQueReponer { get; set; }

    [ObservableProperty]
    public partial string EstadoInventario { get; set; } = string.Empty;

    public async Task CargarAsync()
    {
        var ahora = reloj.GetLocalNow().DateTime;
        var hoy = DateOnly.FromDateTime(ahora);
        var (inicioMes, finMes) = Periodos.Resolver(Periodo.EsteMes, hoy, null, null);

        var negocio = await configuracion.ObtenerAsync();
        Saludo = $"{SaludoSegunLaHora(ahora.Hour)}, {negocio.NombreNegocio}";
        Fecha = Mayuscula(hoy.ToString("dddd d 'de' MMMM 'de' yyyy", CultureInfo.CurrentCulture));

        var deHoy = await ventas.BuscarAsync(new FiltroVentas(Desde: hoy, Hasta: hoy));
        int cantidadHoy = deHoy.Ventas.Count(v => !v.Anulada);
        VendidoHoy = FormatoMoneda.Formatear(deHoy.TotalVendido);
        VentasDeHoy = cantidadHoy switch
        {
            0 => "Aún no hay ventas hoy",
            1 => "1 venta",
            _ => $"{cantidadHoy} ventas",
        };
        PorCobrar = FormatoMoneda.Formatear(deHoy.PorCobrar);
        ClientesQueDeben = deHoy.ClientesQueDeben switch
        {
            0 => "Nadie le debe",
            1 => "1 cliente debe",
            _ => $"{deHoy.ClientesQueDeben} clientes deben",
        };

        var delMes = await balance.CalcularAsync(inicioMes!.Value, finMes!.Value);
        var indicadores = delMes.Datos.Indicadores;
        VendidoDelMes = FormatoMoneda.Formatear(indicadores.VentasBrutas.Valor);
        MesConPerdida = indicadores.UtilidadNeta.Valor < 0;
        GananciaDelMes = MesConPerdida
            ? $"Pérdida de {FormatoMoneda.Formatear(-indicadores.UtilidadNeta.Valor)}"
            : $"Ganancia de {FormatoMoneda.Formatear(indicadores.UtilidadNeta.Valor)}";

        var recientes = await ventas.BuscarAsync(new FiltroVentas(Desde: hoy.AddDays(-DiasDeVentasRecientes), Hasta: hoy));
        Colecciones.Reemplazar(UltimasVentas, recientes.Ventas
            .OrderByDescending(v => v.Fecha)
            .Take(MaximoPorLista)
            .Select(v => new VentaReciente(
                v.Id,
                v.Numero,
                CuandoFue(v.Fecha, hoy),
                v.Cliente ?? "Cliente de contado",
                v.Productos,
                FormatoMoneda.Formatear(v.Bruto),
                v.Estado)));

        var deudores = await clientes.BuscarAsync(new FiltroClientes(SoloQueDeben: true));
        Colecciones.Reemplazar(QuienesDeben, deudores.Clientes
            .Take(MaximoPorLista)
            .Select(c => new ClienteQueDebe(c.Nombre, FormatoMoneda.Formatear(c.Deuda!.Saldo))));

        var bajos = (await productos.BuscarAsync(new FiltroProductos()))
            .Where(p => p.StockBajo || p.StockActual <= 0)
            .OrderBy(p => p.StockActual)
            .ThenBy(p => p.Nombre)
            .ToList();
        HayQueReponer = bajos.Count > 0;
        EstadoInventario = HayQueReponer ? bajos.Count.ToString(CultureInfo.CurrentCulture) : "Al día";
        ProductosPorReponer = bajos.Count switch
        {
            0 => "Ningún producto por reponer",
            1 => "producto por reponer",
            _ => "productos por reponer",
        };
        Colecciones.Reemplazar(PorReponer, bajos
            .Take(MaximoPorLista)
            .Select(p => new ProductoPorReponer(
                p.Nombre, p.StockActual <= 0 ? "Agotado" : $"Quedan {p.StockActual}", p.StockActual <= 0)));
    }

    public static string SaludoSegunLaHora(int hora) => hora switch
    {
        < 5 => "Buenas noches",
        < 12 => "Buenos días",
        < 19 => "Buenas tardes",
        _ => "Buenas noches",
    };

    [RelayCommand]
    private void AbrirVenta(VentaReciente? venta)
    {
        if (venta is null)
        {
            return;
        }

        ventaPorAbrir.Pedir(venta.Id, venta.Numero);
        navegador.IrA(typeof(VentasPage));
    }

    [RelayCommand]
    private void Vender() => navegador.IrA(typeof(VenderPage));

    [RelayCommand]
    private void VerProductos() => navegador.IrA(typeof(ProductosPage));

    [RelayCommand]
    private void RegistrarGasto() => navegador.IrA(typeof(GastosPage));

    [RelayCommand]
    private void VerBalance() => navegador.IrA(typeof(BalancePage));

    [RelayCommand]
    private void VerVentas() => navegador.IrA(typeof(VentasPage));

    [RelayCommand]
    private void VerClientes() => navegador.IrA(typeof(ClientesPage));

    private static string CuandoFue(DateTime fecha, DateOnly hoy)
    {
        var dia = DateOnly.FromDateTime(fecha);
        string hora = fecha.ToString("h:mm tt", CultureInfo.CurrentCulture);
        return dia == hoy ? $"Hoy, {hora}"
            : dia == hoy.AddDays(-1) ? $"Ayer, {hora}"
            : fecha.ToString("d 'de' MMM", CultureInfo.CurrentCulture);
    }

    private static string Mayuscula(string texto) =>
        texto.Length == 0 ? texto : char.ToUpper(texto[0], CultureInfo.CurrentCulture) + texto[1..];
}
