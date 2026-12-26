using System.Globalization;
using Treoven.Application.Caja;
using Treoven.Desktop.Caja;
using Treoven.Desktop.Gastos;
using Treoven.Desktop.Inicio;
using Treoven.Desktop.Tests.Caja;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Tests.Ventas.Clientes;
using Treoven.Desktop.Tests.Ventas.Lista;
using Treoven.Domain.Caja;
using Treoven.Domain.Common;
using static Treoven.Desktop.Tests.Caja.CajaDePrueba;

namespace Treoven.Desktop.Tests.Inicio;

public sealed class CajaEnInicioTests
{
    private readonly CajaFalsa _caja = new() { Estado = Abierta() };
    private readonly NavegadorFalso _navegador = new();
    private readonly RegistroFalso<InicioViewModel> _registro = new();
    private readonly InicioViewModel _vm;

    public CajaEnInicioTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _vm = new InicioViewModel(
            new InicioFalso(), _caja, new ConfiguracionFalsa(), new ImagenesFalsas(), _navegador, new GastoPorRegistrar(),
            new RelojFijo(new DateTimeOffset(2026, 12, 22, 17, 0, 0, TimeSpan.FromHours(-5))), _registro);
    }

    [Fact]
    public async Task EnCajaAhora_ConCajaAbierta()
    {
        await _vm.CargarAsync();

        _vm.EnCaja.ShouldBe(new CajaAhora("$ 430.000", "Abierta desde las 8:12 a.\u00a0m."));
        _vm.EnCaja!.Lectura.ShouldBe("En caja ahora: $ 430.000. Abierta desde las 8:12 a.\u00a0m.");
    }

    [Fact]
    public Task EnCajaAhora_SinAbrir() => DiceAsync(SinAbrir(), "Sin abrir", "Abrir la caja");

    [Fact]
    public Task EnCajaAhora_Cerrada() => DiceAsync(CerradaHoy(), "$ 428.000", "Cerrada a las 7:15 p.\u00a0m.");

    [Fact]
    public Task EnCajaAhora_CerradaYConOtraVenta_LaCuenta() => DiceAsync(
        CerradaHoy(despues: new HechoDeCaja(A(19, 40), RubroDeCaja.Ventas, Money.De(62_000m), NumeroDeVenta: 220)),
        "$ 490.000",
        "Cambió después de cerrar");

    [Fact]
    public Task EnCajaAhora_CerradaYConElMismoTotal_SigueIgual() => DiceAsync(
        CerradaHoy(despues:
        [
            new HechoDeCaja(A(19, 50), RubroDeCaja.Gastos, Money.De(-62_000m), Detalle: "Aseo"),
            new HechoDeCaja(A(19, 40), RubroDeCaja.Ventas, Money.De(62_000m), NumeroDeVenta: 220),
        ]),
        "$ 428.000",
        "Cerrada a las 7:15 p.\u00a0m.");

    [Fact]
    public Task EnCajaAhora_CerradaYConUnPagoCorregido_EsLoContado()
    {
        var cerrada = CerradaHoy();
        HechoDeCaja[] sinLaVenta = [.. Hechos.SkipLast(1)];
        return DiceAsync(
            cerrada with
            {
                DeHoy = cerrada.DeHoy! with { CuentaCorregida = CuentaDeCaja.De(Money.De(100_000m), sinLaVenta) },
                Hechos = sinLaVenta,
            },
            "$ 428.000",
            "Cerrada a las 7:15 p.\u00a0m.");
    }

    [Fact]
    public Task EnCajaAhora_DeAyerSinCerrar() => DiceAsync(SinCerrar(), "Sin cerrar", "La del lunes 21");

    [Theory]
    [InlineData(100_000.50)]
    [InlineData(12_500_000)]
    [InlineData(-900_000)]
    public async Task ConCajaAbierta_EsLaMismaCifraQueLaPantallaDeCaja(double baseInicial)
    {
        _caja.Estado = Abierta(baseInicial: (decimal)baseInicial);
        var pantalla = new CajaDePrueba(_caja.Estado).ViewModel;

        await _vm.CargarAsync();
        await pantalla.CargarAsync();

        _vm.EnCaja!.Cifra.ShouldBe(pantalla.Esperado);
    }

    [Fact]
    public async Task AlVolverAEntrar_SeLeeOtraVez()
    {
        _caja.Estado = SinAbrir();
        await _vm.CargarAsync();
        _caja.Estado = Abierta();

        await _vm.CargarAsync();

        _vm.EnCaja!.Cifra.ShouldBe("$ 430.000");
    }

    [Fact]
    public async Task SiLaCajaNoSePuedeLeer_LasDemasCifrasSiguen()
    {
        _caja.ErrorAlLeer = new InvalidOperationException("base dañada");

        await _vm.CargarAsync();

        _vm.EnCaja.ShouldBe(new CajaAhora("Sin datos", "No se pudo leer la caja"));
        (_vm.VendidoHoy, _vm.PorCobrar, _vm.Barras.Count).ShouldBe(("$ 1.284.000", "$ 940.000", 14));
        _registro.Errores.ShouldBe([_caja.ErrorAlLeer]);
    }

    [Fact]
    public void TocarLaCifra_LlevaACaja()
    {
        _vm.VerCajaCommand.Execute(null);

        _navegador.Pagina.ShouldBe(typeof(CajaPage));
    }

    private async Task DiceAsync(EstadoDeCaja estado, string cifra, string detalle)
    {
        _caja.Estado = estado;

        await _vm.CargarAsync();

        _vm.EnCaja.ShouldBe(new CajaAhora(cifra, detalle));
    }
}
