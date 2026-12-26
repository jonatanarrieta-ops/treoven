using System.Globalization;
using Ivranoq.Desktop.Balance;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Desktop.Tests.Ventas.Lista;
using Wpf.Ui.Controls;

namespace Ivranoq.Desktop.Tests.Balance;

public sealed class BalanceViewModelTests
{
    private readonly BalanceFalso _servicio = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly BalanceViewModel _vm;

    public BalanceViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _vm = new BalanceViewModel(
            _servicio,
            new BalancesGuardadosViewModel(_servicio, _dialogos),
            new RelojFijo(new DateTimeOffset(2026, 12, 15, 9, 0, 0, TimeSpan.FromHours(-5))));
    }

    [Fact]
    public async Task Cargar_CalculaEsteMesYMuestraElResultado()
    {
        await _vm.CargarAsync();

        _servicio.Calculado.ShouldBe((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));
        _vm.TextoPeriodo.ShouldBe("Del 1 al 31 de diciembre de 2026");
        (_vm.TituloDelResultado, _vm.UtilidadNeta, _vm.EsGanancia).ShouldBe(("Le quedaron", "$ 220.000", true));
        _vm.Cascada.Count.ShouldBe(7);
        _vm.Cascada[^1].Monto.ShouldBe(_vm.UtilidadNeta);
        _vm.DeCadaCien!.Texto.ShouldBe("De cada $ 100 que vendió, ganó $ 22");
        _vm.Canales.Select(c => (c.Etiqueta, c.Valor, c.Nota)).ShouldBe(
            [("Tienda física", "$ 750.000", "75 %"), ("WhatsApp", "$ 250.000", "25 %")]);
        _vm.Categorias.ShouldBe([new BarraHorizontal("Libretas", "$ 1.000.000", null, 1)]);
        _vm.Pagos.ShouldBe([new BarraHorizontal("Efectivo", "$ 800.000", null, 1)]);
        _vm.DineroRecibido.ShouldBe("$ 800.000");
        (_vm.TituloDeVentas, _vm.CuandoVendio).ShouldBe(("Ventas por día", "diciembre"));
        _vm.VentasEnElTiempo.Count.ShouldBe(31);
        (_vm.SinVentas, _vm.SinPagos).ShouldBe((false, false));
        _vm.Fechas.Opciones.ShouldNotContain(p => p.Periodo == Periodo.Todo);
        _vm.Fechas.Opciones.ShouldNotContain(p => p.Periodo == Periodo.UltimosTresMeses);
    }

    [Fact]
    public async Task ConPerdida_LoDiceConPalabrasYConElSigno()
    {
        _servicio.Indicadores = BalanceFalso.ConGanancia with { GastosFijos = Domain.Common.Money.De(715_000m) };

        await _vm.CargarAsync();

        (_vm.TituloDelResultado, _vm.UtilidadNeta, _vm.EsGanancia).ShouldBe(("Pérdida", "−$ 95.000", false));
        _vm.DeCadaCien!.Texto.ShouldBe("De cada $ 100 que vendió, perdió $ 9");
    }

    [Fact]
    public async Task SinMovimientos_NoHayFraseNiGraficas()
    {
        _servicio.Vaciar();

        await _vm.CargarAsync();

        _vm.UtilidadNeta.ShouldBe("$ 0");
        _vm.DeCadaCien.ShouldBeNull();
        (_vm.SinVentas, _vm.SinPagos).ShouldBe((true, true));
        _vm.Canales.ShouldBeEmpty();
        _vm.Categorias.ShouldBeEmpty();
        _vm.Pagos.ShouldBeEmpty();
    }

    [Fact]
    public async Task ConAbonosYSinVentas_SeVeComoLePagaron()
    {
        _servicio.Vaciar();
        _servicio.Pagos = [new("Nequi", 40_000m)];

        await _vm.CargarAsync();

        (_vm.SinVentas, _vm.SinPagos).ShouldBe((true, false));
    }

    [Fact]
    public async Task Comparacion_ElMesEnCursoFrenteAlAnteriorCompleto()
    {
        await _vm.CargarAsync();

        _vm.Comparacion.Select(b => (b.Nombre, b.Monto)).ShouldBe(
            [("Diciembre", "$ 220.000"), ("Noviembre completo", "$ 200.000")]);

        Elegir(Periodo.MesAnterior);

        _vm.Comparacion.Select(b => b.Nombre).ShouldBe(["Noviembre", "Octubre"]);
    }

    [Fact]
    public async Task SinDatosDelPeriodoAnterior_NoHayComparacion()
    {
        _servicio.AnteriorTieneDatos = false;

        await _vm.CargarAsync();

        _vm.Comparacion.ShouldBeEmpty();
    }

    [Fact]
    public async Task LoQueTiene_DiceAQueFechaEsYElPrecioDeVentaSoloSeVeHoy()
    {
        await _vm.CargarAsync();

        _vm.TituloDeLoQueTiene.ShouldBe("Lo que tiene hoy");
        _vm.LoQueTiene.ShouldBe(
        [
            new DatoDeLaTienda("Le deben sus clientes", "$ 200.000"),
            new DatoDeLaTienda("Mercancía a precio real", "$ 500.000", "40 unidades"),
            new DatoDeLaTienda("Si la vende toda", "$ 1.400.000"),
            new DatoDeLaTienda("Compró este mes", "$ 900.000", "No se resta: sigue en la tienda"),
        ]);

        Elegir(Periodo.MesAnterior);

        _servicio.Calculado.ShouldBe((new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)));
        _vm.TituloDeLoQueTiene.ShouldBe("Lo que tenía al 30 de noviembre");
        _vm.LoQueTiene.Select(d => d.Nombre).ShouldBe(["Le debían sus clientes", "Mercancía a precio real", "Compró en noviembre"]);
    }

    [Fact]
    public async Task UnAnio_VaPorMes()
    {
        await _vm.CargarAsync();

        Elegir(Periodo.EsteAnio);

        (_vm.TituloDeVentas, _vm.CuandoVendio, _vm.VentasEnElTiempo.Count).ShouldBe(("Ventas por mes", "2026", 12));
    }

    [Fact]
    public async Task Guardar_MarcaComoGuardadoYActualizaCuantosHay()
    {
        await _vm.CargarAsync();
        _vm.Guardados.Titulo.ShouldBe("Guardados (0)");
        _vm.TextoGuardar.ShouldBe("Guardar balance");

        await _vm.GuardarCommand.ExecuteAsync(null);

        _servicio.Guardado.ShouldBe((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));
        _vm.YaGuardado.ShouldBeTrue();
        _vm.TextoGuardar.ShouldBe("Balance guardado");
        _vm.Guardados.Titulo.ShouldBe("Guardados (1)");
        _vm.Aviso.Mensaje.ShouldBe("Balance del 1 al 31 de diciembre de 2026 guardado.");
    }

    [Fact]
    public async Task Guardar_SiFallaLaRelectura_DiceQueSeGuardoYNoLoPideOtraVez()
    {
        await _vm.CargarAsync();
        _servicio.FallaAlListar = true;

        await Should.ThrowAsync<InvalidOperationException>(() => _vm.GuardarCommand.ExecuteAsync(null));

        (_vm.Aviso.EstaVisible, _vm.Aviso.Mensaje).ShouldBe((true, "Balance del 1 al 31 de diciembre de 2026 guardado."));
        _vm.YaGuardado.ShouldBeTrue();
    }

    [Fact]
    public async Task Eliminar_AunqueNoSePuedaReleer_DiceQueSeElimino()
    {
        await _vm.CargarAsync();
        await _vm.GuardarCommand.ExecuteAsync(null);
        _servicio.FallaAlListar = true;

        await _vm.Guardados.EliminarCommand.ExecuteAsync(_vm.Guardados.Filas[0]);

        _vm.Aviso.Mensaje.ShouldBe("Balance guardado eliminado.");
        _vm.YaGuardado.ShouldBeFalse();
        _vm.Guardados.SinGuardados.ShouldBeTrue();
    }

    [Fact]
    public async Task EliminarElQueSeVe_DejaGuardarloDeNuevo()
    {
        await _vm.CargarAsync();
        await _vm.GuardarCommand.ExecuteAsync(null);

        await _vm.Guardados.EliminarCommand.ExecuteAsync(_vm.Guardados.Filas[0]);

        _vm.YaGuardado.ShouldBeFalse();
        _vm.Guardados.Titulo.ShouldBe("Guardados (0)");
        (_vm.Aviso.Mensaje, _vm.Aviso.Severidad).ShouldBe(("Balance guardado eliminado.", InfoBarSeverity.Success));
    }

    [Fact]
    public async Task EliminarUnoQueYaNoExiste_LoAvisa()
    {
        _servicio.Guardados.Add(BalanceFalso.Resumen(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)));
        await _vm.CargarAsync();
        _servicio.Guardados.Clear();

        await _vm.Guardados.EliminarCommand.ExecuteAsync(_vm.Guardados.Filas[0]);

        (_vm.Aviso.Mensaje, _vm.Aviso.Severidad).ShouldBe(("Ese balance guardado ya no existe.", InfoBarSeverity.Error));
        _vm.Guardados.Titulo.ShouldBe("Guardados (0)");
    }

    [Fact]
    public async Task AbrirUnGuardado_PoneSuRango()
    {
        _servicio.Guardados.Add(BalanceFalso.Resumen(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31)));
        await _vm.CargarAsync();

        _vm.Guardados.VerCommand.Execute(_vm.Guardados.Filas[0]);

        _vm.Fechas.EligeFechas.ShouldBeTrue();
        (_vm.Fechas.Desde, _vm.Fechas.Hasta).ShouldBe((new DateTime(2026, 10, 1), new DateTime(2026, 10, 31)));
        _servicio.Calculado.ShouldBe((new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31)));
        _vm.TextoPeriodo.ShouldBe("Del 1 al 31 de octubre de 2026");
        _vm.YaGuardado.ShouldBeTrue();
    }

    [Fact]
    public async Task SinUnaDeLasFechas_PideElegirlasYNoCambiaLoQueSeVe()
    {
        await _vm.CargarAsync();
        Elegir(Periodo.Rango);
        string antes = _vm.TextoPeriodo;

        _vm.Fechas.Hasta = null;

        _vm.Aviso.Mensaje.ShouldBe("Elija las fechas del balance.");
        _vm.TextoPeriodo.ShouldBe(antes);
    }

    [Fact]
    public async Task CambiarPeriodo_UnCalculoViejoQueLlegaTarde_NoReemplazaAlNuevo()
    {
        await _vm.CargarAsync();
        _servicio.Retener = true;

        Elegir(Periodo.MesAnterior);
        Elegir(Periodo.Hoy);
        _servicio.Responder(1);
        _servicio.Responder(0);

        _vm.TextoPeriodo.ShouldBe("15 de diciembre de 2026");
    }

    [Fact]
    public async Task QuitarUnaFecha_DescartaElCalculoQueFaltaba()
    {
        await _vm.CargarAsync();
        _servicio.Retener = true;
        Elegir(Periodo.Rango);

        _vm.Fechas.Hasta = null;
        _servicio.Responder(0);

        _vm.TextoPeriodo.ShouldBe("Del 1 al 31 de diciembre de 2026");
    }

    private void Elegir(Periodo periodo) => _vm.Fechas.Seleccionado = _vm.Fechas.Opciones.Single(o => o.Periodo == periodo);
}
