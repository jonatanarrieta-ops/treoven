using System.Globalization;
using Ledger.Desktop.Inicio;
using Ledger.Desktop.Productos;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Clientes;
using Ledger.Desktop.Tests.Ventas.Lista;
using Ledger.Desktop.Ventas.Vender;
using static Ledger.Desktop.Tests.Inicio.InicioFalso;

namespace Ledger.Desktop.Tests.Inicio;

public sealed class InicioViewModelTests
{
    private readonly InicioFalso _inicio = new();
    private readonly NavegadorFalso _navegador = new();
    private readonly InicioViewModel _vm;

    public InicioViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var configuracion = new ConfiguracionFalsa();
        configuracion.Identidad = configuracion.Identidad with { NombreNegocio = "Moda Urbana" };
        _vm = new InicioViewModel(
            _inicio, configuracion, new ImagenesFalsas(), _navegador,
            new RelojFijo(new DateTimeOffset(Hoy.ToDateTime(new TimeOnly(15, 0)), TimeSpan.FromHours(-5))));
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
        (_vm.VendidoDelMes, _vm.MesEnCurso).ShouldBe(("$ 9.870.000", "En lo que va de diciembre"));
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
        _vm.Barras[12].Alto.ShouldBe(InicioViewModel.AltoDelGrafico);
        _vm.Barras[0].Alto.ShouldBe(InicioViewModel.AltoDelGrafico * 400 / 950, 0.01);
        (_vm.HayGrafico, _vm.SinVentas, _vm.SinVentasRecientes).ShouldBe((true, false, false));
    }

    // Un día de una sola venta pequeña no se confunde con uno sin ventas.
    [Fact]
    public async Task Barras_ConUnDiaEnorme_LosDemasSeDistinguenDeCero()
    {
        _inicio.Resumen = _inicio.Resumen with { UltimosDias = Dias(0, 10, 0, 125_250_000, 30) };

        await _vm.CargarAsync();

        _vm.Barras[3].Alto.ShouldBe(InicioViewModel.AltoDelGrafico);
        _vm.Barras[1].Alto.ShouldBe(_vm.Barras[4].Alto);
        _vm.Barras[1].Alto.ShouldBeGreaterThan(_vm.Barras[0].Alto + 3);
    }

    [Fact]
    public async Task Barras_TodosLosDiasEnCero_LoDice()
    {
        _inicio.Resumen = _inicio.Resumen with { UltimosDias = Dias(new int[14]) };

        await _vm.CargarAsync();

        _vm.Barras.Select(b => b.Alto).Distinct().ShouldHaveSingleItem().ShouldBeLessThan(5);
        (_vm.HayGrafico, _vm.SinVentas, _vm.SinVentasRecientes).ShouldBe((true, false, true));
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

        _vm.VerProductosCommand.Execute(null);
        _navegador.Pagina.ShouldBe(typeof(ProductosPage));
    }
}
