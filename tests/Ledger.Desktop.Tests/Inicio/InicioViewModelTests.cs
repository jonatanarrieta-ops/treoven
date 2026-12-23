using System.Globalization;
using Ledger.Desktop.Gastos;
using Ledger.Desktop.Inicio;
using Ledger.Desktop.Productos;
using Ledger.Desktop.Tests.Caja;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Clientes;
using Ledger.Desktop.Tests.Ventas.Lista;
using Ledger.Desktop.Ventas.Vender;
using Microsoft.Extensions.Logging.Abstractions;
using static Ledger.Desktop.Tests.Inicio.InicioFalso;

namespace Ledger.Desktop.Tests.Inicio;

public sealed class InicioViewModelTests
{
    private readonly InicioFalso _inicio = new();
    private readonly CajaFalsa _caja = new() { Estado = CajaDePrueba.SinAbrir() };
    private readonly NavegadorFalso _navegador = new();
    private readonly ConfiguracionFalsa _configuracion = new();
    private readonly GastoPorRegistrar _gastoPorRegistrar = new();
    private readonly InicioViewModel _vm;

    public InicioViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _configuracion.Identidad = _configuracion.Identidad with { NombreNegocio = "Moda Urbana" };
        _vm = ConLaHora(Hoy.ToDateTime(new TimeOnly(15, 0)));
    }

    [Theory]
    [InlineData(6, "Buenos días")]
    [InlineData(11, "Buenos días")]
    [InlineData(12, "Buenas tardes")]
    [InlineData(18, "Buenas tardes")]
    [InlineData(19, "Buenas noches")]
    [InlineData(0, "Buenas noches")]
    public void Saludo_DependeDeLaHora(int hora, string esperado) =>
        InicioViewModel.SaludoSegunLaHora(hora).ShouldBe(esperado);

    [Fact]
    public async Task Cargar_SaludaYMuestraLasCifras()
    {
        await _vm.CargarAsync();

        _vm.Saludo.ShouldBe("Buenas tardes, Moda Urbana");
        _vm.Fecha.ShouldBe("Sábado 19 de diciembre");
        (_vm.VendidoHoy, _vm.VentasDeHoy).ShouldBe(("$ 1.284.000", "14 ventas"));
        _vm.GananciaDelMes.ShouldBe("$ 6.950.000");
        _vm.PorCobrar.ShouldBe("$ 940.000");
    }

    [Fact]
    public async Task LasBarras_ConCentavos_VanEnPesosEnteros()
    {
        _inicio.Resumen = _inicio.Resumen with { UltimosDias = [new(Hoy, 580_000.49m)] };

        await _vm.CargarAsync();

        _vm.Barras.Single().Valor.ShouldBe("$ 580.000");
    }

    // El total es la misma cifra que "Le deben sus clientes" en Balance.
    [Fact]
    public async Task VendidoHoyYPorCobrar_ConCentavos_VanEnPesosEnteros()
    {
        _inicio.Resumen = _inicio.Resumen with { VendidoHoy = 1_284_000.49m, PorCobrar = 940_000.50m };

        await _vm.CargarAsync();

        (_vm.VendidoHoy, _vm.PorCobrar).ShouldBe(("$ 1.284.000", "$ 940.001"));
    }

    [Theory]
    [InlineData(0, "Aún no hay ventas hoy")]
    [InlineData(1, "1 venta")]
    [InlineData(14, "14 ventas")]
    public async Task VentasDeHoy_DiceCuantas(int cuantas, string esperado)
    {
        _inicio.Resumen = _inicio.Resumen with { VentasDeHoy = cuantas };

        await _vm.CargarAsync();

        _vm.VentasDeHoy.ShouldBe(esperado);
    }

    [Fact]
    public async Task Mes_ConAnterior()
    {
        await _vm.CargarAsync();

        _vm.MesAnterior.ShouldBe("Noviembre completo: $ 6.435.000");
        _vm.MesConPerdida.ShouldBeFalse();
    }

    [Fact]
    public async Task Mes_ConElAnteriorEnPerdida()
    {
        _inicio.Resumen = _inicio.Resumen with { GananciaDelMesAnterior = -80_000m };

        await _vm.CargarAsync();

        _vm.MesAnterior.ShouldBe("Noviembre completo: −$ 80.000");
    }

    [Fact]
    public async Task Mes_SinAnterior()
    {
        _inicio.Resumen = _inicio.Resumen with { GananciaDelMesAnterior = null };

        await _vm.CargarAsync();

        _vm.MesAnterior.ShouldBe("Sin datos de noviembre");
    }

    [Fact]
    public async Task Mes_ConPerdida()
    {
        _inicio.Resumen = _inicio.Resumen with { GananciaDelMes = -120_000m };

        await _vm.CargarAsync();

        _vm.GananciaDelMes.ShouldBe("−$ 120.000");
        _vm.MesConPerdida.ShouldBeTrue();
    }

    [Theory]
    [InlineData(6, 2, "2 clientes con más de 30 días", true)]
    [InlineData(6, 1, "1 cliente con más de 30 días", true)]
    [InlineData(6, 0, "6 clientes deben", false)]
    [InlineData(1, 0, "1 cliente debe", false)]
    [InlineData(0, 0, "Nadie le debe", false)]
    public async Task PorCobrar(int deben, int vencidos, string esperado, bool enRojo)
    {
        _inicio.Resumen = _inicio.Resumen with { ClientesQueDeben = deben, ClientesVencidos = vencidos };

        await _vm.CargarAsync();

        (_vm.QuienesDeben, _vm.HayVencidos).ShouldBe((esperado, enRojo));
    }

    [Theory]
    [InlineData(2, 5, "Quedan 2 de 5", 40, false)]
    [InlineData(1, 4, "Queda 1 de 4", 25, false)]
    [InlineData(4, 4, "Quedan 4 de 4", 100, false)]
    [InlineData(0, 4, "Agotado", 0, true)]
    [InlineData(0, null, "Agotado", 0, true)]
    [InlineData(-1, 3, "Agotado", 0, true)]
    public async Task Reponer_DiceCuantoQueda(int stock, int? minimo, string esperado, double avance, bool agotado)
    {
        _inicio.Resumen = _inicio.Resumen with { PorReponer = [Producto("Gorra", stock, minimo, "gorra")] };

        await _vm.CargarAsync();

        _vm.PorReponer.ShouldBe([new FilaPorReponer("Gorra", "miniaturas/gorra.jpg", esperado, avance, agotado)]);
        _vm.CuantosPorReponer.ShouldBe("1 producto");
    }

    [Fact]
    public async Task Reponer_MuestraCincoYDiceCuantosSon()
    {
        await _vm.CargarAsync();

        _vm.PorReponer.Count.ShouldBe(5);
        _vm.PorReponer[0].Nombre.ShouldBe("Pantalón cargo");
        _vm.CuantosPorReponer.ShouldBe("6 productos");
        _vm.NadaPorReponer.ShouldBeFalse();
    }

    [Fact]
    public async Task Reponer_SiNoFaltaNada_LoDice()
    {
        _inicio.Resumen = _inicio.Resumen with { PorReponer = [] };

        _vm.NadaPorReponer.ShouldBeFalse();
        await _vm.CargarAsync();

        _vm.NadaPorReponer.ShouldBeTrue();
    }

    [Fact]
    public async Task Barras_UnaPorDiaConHoyResaltado()
    {
        await _vm.CargarAsync();

        _vm.Barras.Select(b => b.Etiqueta).ShouldBe(["6", "7", "8", "9", "10", "11", "12", "13", "14", "15", "16", "17", "18", "19"]);
        _vm.Barras.Where(b => !b.Tenue).ShouldHaveSingleItem().Lectura.ShouldBe("Sábado 19 de diciembre: $ 580.000");
        _vm.Barras[12].Parte.ShouldBe(1);
        _vm.Barras[0].Parte.ShouldBe(400d / 950, 0.001);
        (_vm.HayGrafico, _vm.SinVentas, _vm.SinVentasRecientes).ShouldBe((true, false, false));
    }

    // Un día de una sola venta pequeña no se confunde con uno sin ventas.
    [Fact]
    public async Task Barras_ConUnDiaEnorme_LosDemasSeDistinguenDeCero()
    {
        _inicio.Resumen = _inicio.Resumen with { UltimosDias = Dias(0, 10, 0, 125_250_000, 30) };

        await _vm.CargarAsync();

        _vm.Barras[3].Parte.ShouldBe(1);
        _vm.Barras[1].AltoMinimo.ShouldBeGreaterThan(_vm.Barras[0].AltoMinimo + 3);
    }

    [Fact]
    public async Task Barras_TodosLosDiasEnCero_LoDice()
    {
        _inicio.Resumen = _inicio.Resumen with { UltimosDias = Dias(new int[14]) };

        await _vm.CargarAsync();

        _vm.Barras.ShouldAllBe(b => b.Parte == 0 && b.AltoMinimo < 5);
        (_vm.HayGrafico, _vm.SinVentas, _vm.SinVentasRecientes).ShouldBe((true, false, true));
    }

    // Las cifras se leyeron antes de la medianoche y se muestran después: todo sigue hablando del mismo día.
    [Fact]
    public async Task SiCambiaElDiaMientrasSeLee_TodoEsDelDiaDeLasCifras()
    {
        var vm = ConLaHora(Hoy.AddDays(13).ToDateTime(default));

        await vm.CargarAsync();

        vm.Fecha.ShouldBe("Sábado 19 de diciembre");
        vm.MesAnterior.ShouldStartWith("Noviembre");
        vm.Barras.Where(b => !b.Tenue).ShouldHaveSingleItem().Etiqueta.ShouldBe("19");
    }

    // Unas cifras pueden ser de antes de la medianoche: al volver a la página se leen otra vez, y una sola.
    [Fact]
    public async Task SiCambiaElDiaMientrasSeLee_AlVolverSeLeeOtraVez()
    {
        var reloj = new RelojFijo(new DateTimeOffset(2026, 12, 19, 23, 59, 0, TimeSpan.FromHours(-5)));
        var vm = new InicioViewModel(
            _inicio, _caja, _configuracion, new ImagenesFalsas(), _navegador, _gastoPorRegistrar, reloj,
            NullLogger<InicioViewModel>.Instance);
        _inicio.Retener = true;
        var lectura = vm.CargarAsync();
        reloj.Ahora = reloj.Ahora.AddMinutes(2);
        _inicio.Responder(0);
        await lectura;
        _inicio.Retener = false;

        await vm.RevisarElDiaAsync();
        await vm.RevisarElDiaAsync();

        _caja.Lecturas.ShouldBe(2);
    }

    [Fact]
    public async Task UnNegocioSinVentas_NoMuestraElGrafico()
    {
        _inicio.Resumen = _inicio.Resumen with { UltimosDias = Dias(new int[14]), HayVentas = false };

        await _vm.CargarAsync();

        (_vm.HayGrafico, _vm.SinVentas, _vm.SinVentasRecientes).ShouldBe((false, true, false));
    }

    [Fact]
    public async Task Cargar_DosVeces_LaLecturaViejaQueLlegaTardeNoReemplazaALaNueva()
    {
        _inicio.Retener = true;
        var vieja = _vm.CargarAsync();
        _inicio.Resumen = _inicio.Resumen with { VendidoHoy = 99_000m };
        var nueva = _vm.CargarAsync();

        _inicio.Responder(1);
        _inicio.Responder(0);
        await Task.WhenAll(vieja, nueva);

        _vm.VendidoHoy.ShouldBe("$ 99.000");
    }

    [Fact]
    public void LosBotones_LlevanASuPantalla()
    {
        _vm.NuevaVentaCommand.Execute(null);
        _navegador.Pagina.ShouldBe(typeof(VenderPage));

        _vm.RegistrarGastoCommand.Execute(null);
        _navegador.Pagina.ShouldBe(typeof(GastosPage));
        _gastoPorRegistrar.Tomar().ShouldBeTrue();

        _vm.VerProductosCommand.Execute(null);
        _navegador.Pagina.ShouldBe(typeof(ProductosPage));
    }

    private InicioViewModel ConLaHora(DateTime ahora) => new(
        _inicio, _caja, _configuracion, new ImagenesFalsas(), _navegador, _gastoPorRegistrar,
        new RelojFijo(new DateTimeOffset(ahora, TimeSpan.FromHours(-5))), NullLogger<InicioViewModel>.Instance);
}
