using Ledger.Application.Caja;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Common;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;
using static Ledger.Desktop.Tests.Caja.CajaDePrueba;
using static Ledger.Desktop.Tests.Caja.DiasDePrueba;

namespace Ledger.Desktop.Tests.Caja;

public sealed class DiasDeCajaViewModelTests
{
    [Fact]
    public async Task MezclaCajasYDiasSinCaja_DelMasRecienteAlMasAntiguo()
    {
        var dias = await DiasDePrueba.CargarAsync();

        dias.ViewModel.Dias.Select(d => (d.Dia.Day, d.DiaDeLaSemana, d.Titulo, d.Detalle, d.Estado.Texto)).ShouldBe(
        [
            (21, "lun", "Contó $ 512.000", "8:00 a.\u00a0m. a 7:00 p.\u00a0m.", "Cuadró"),
            (19, "sáb", "Contó $ 561.000", "Di vueltas de más a un cliente", "Faltaron $ 5.000"),
            (18, "vie", "Contó $ 439.000", "Un cliente no recibió las vueltas", "Sobraron $ 2.000"),
            (17, "jue", "Efectivo del día $ 214.000", "No se abrió la caja", "Sin caja"),
            (16, "mié", "Contó $ 438.000", "8:00 a.\u00a0m. a 7:00 p.\u00a0m.", "Cuadró"),
        ]);
        dias.ViewModel.Elegido.ShouldBe(dias.ViewModel.Dias[0]);
        dias.ViewModel.SinDias.ShouldBeFalse();
        dias.Servicio.Historiales.ShouldBe([(new DateOnly(2026, 9, 22), new DateOnly(2026, 12, 31))]);
    }

    [Fact]
    public async Task AgrupaPorMes_YCuentaCuantosCuadraron()
    {
        var noviembre = new DateOnly(2026, 11, 30);
        var dias = await DiasDePrueba.CargarAsync(new(
            [Dia(20, 300_000m), .. DeLaMaqueta.Dias, El(noviembre, Cerrada(1, 100_000m, 90_000m, "No sé"))],
            [.. DeLaMaqueta.SinCaja, new DiaSinCaja(noviembre.AddDays(-1), 20_000m, 1)]));

        dias.ViewModel.Dias.Select(d => d.Dia.Day).ShouldBe([21, 20, 19, 18, 17, 16, 30, 29]);
        dias.ViewModel.Dias.Take(6).ShouldAllBe(d => d.Mes == new MesDeCaja("Diciembre", "2 cuadraron, 2 no"));
        dias.ViewModel.Dias.Skip(6).ShouldAllBe(d => d.Mes == new MesDeCaja("Noviembre", "1 no cuadró"));
    }

    [Theory]
    [InlineData(0, 0, "")]
    [InlineData(1, 0, "1 cuadró")]
    [InlineData(3, 0, "3 cuadraron")]
    [InlineData(0, 1, "1 no cuadró")]
    [InlineData(0, 2, "2 no cuadraron")]
    [InlineData(1, 1, "1 cuadró, 1 no")]
    public async Task LaCuentaDelMes_SeLeeBienConCualquierCantidad(int cuadran, int noCuadran, string esperado)
    {
        var dias = await DiasDePrueba.CargarAsync(new(
            [
                .. Enumerable.Range(0, cuadran).Select(i => Cerrada(20 - i, 200_000m, 200_000m)),
                .. Enumerable.Range(0, noCuadran).Select(i => Cerrada(10 - i, 200_000m, 100_000m, "No sé")),
            ],
            [new DiaSinCaja(new DateOnly(2026, 12, 1), 10_000m, 1)]));

        dias.ViewModel.Dias[^1].Mes.Cuantos.ShouldBe(esperado);
    }

    [Fact]
    public async Task ElegirUnDia_MuestraSuCuenta()
    {
        var dias = await DiasDePrueba.CargarAsync(new(
            [Cerrada(21, 512_000m, 512_000m), Completa(19, 50_000m, -5_000m, "Di vueltas de más")], []));

        dias.Elegir(19);

        var cuenta = dias.ViewModel.Elegido!.Cuenta;
        cuenta.Fecha.ShouldBe("Sábado 19 de diciembre");
        cuenta.Horario.ShouldBe("8:00 a.\u00a0m. a 7:00 p.\u00a0m.");
        cuenta.Estado.ShouldBe(new EstadoDelDia("Faltaron $ 5.000", TonoDelDia.Falta));
        cuenta.Renglones.Select(r => (r.Rubro, r.Valor)).ShouldBe(
        [
            ("Empezó con", "$ 50.000"),
            ("Ventas", "+$ 150.000"),
            ("Abonos", "+$ 50.000"),
            ("Gastos", "−$ 50.000"),
            ("Metió", "+$ 50.000"),
            ("Sacó", "−$ 50.000"),
            ("Devoluciones", "−$ 50.000"),
        ]);
        (cuenta.Debia, cuenta.Contado, cuenta.Nota, cuenta.LoQueCambio, cuenta.Explicacion)
            .ShouldBe(("$ 150.000", "$ 145.000", "Di vueltas de más", "", ""));
    }

    [Fact]
    public async Task DiaCorregido_DiceCuantoDebiaHaber()
    {
        var corregido = Cerrada(19, 566_000m, 561_000m, "No sé") with { CuentaCorregida = Dia(19, 531_000m).Cuenta };
        var dias = await DiasDePrueba.CargarAsync(new([corregido], []));

        var cuenta = dias.ViewModel.Elegido!.Cuenta;
        cuenta.LoQueCambio.ShouldBe("Con lo que cambió después de cerrar, debía haber $\u00a0531.000.");

        // Lo guardado al cerrar no cambia.
        (cuenta.Debia, cuenta.Estado.Texto).ShouldBe(("$ 566.000", "Faltaron $ 5.000"));
    }

    // Cambió un rubro por otro, o solo los centavos.
    [Theory]
    [InlineData(0)]
    [InlineData(0.4)]
    public async Task DiaCorregidoConElMismoTotal_NoDaOtraCifra(double centavos)
    {
        var caja = Cerrada(19, 566_000m, 566_000m);
        var corregida = caja.Cuenta with
        {
            Ventas = caja.Cuenta.Ventas - Money.De(50_000m), Abonos = Money.De(50_000m + (decimal)centavos),
        };
        var dias = await DiasDePrueba.CargarAsync(new([caja with { CuentaCorregida = corregida }], []));

        dias.ViewModel.Elegido!.Cuenta.LoQueCambio.ShouldBe("Algo cambió después de cerrar.");
    }

    // Que ahí no se ofrezca el PDF se comprueba cuando exista el botón.
    [Theory]
    [InlineData(3, "Hubo 3 pagos en efectivo por $\u00a0214.000. Como no se abrió la caja, no hay cuenta para comparar.")]
    [InlineData(1, "Hubo 1 pago en efectivo por $\u00a0214.000. Como no se abrió la caja, no hay cuenta para comparar.")]
    public async Task DiaSinCaja_SoloDiceLoQueSeCobroEnEfectivo(int cobros, string esperado)
    {
        var dias = await DiasDePrueba.CargarAsync(new([], [new DiaSinCaja(new DateOnly(2026, 12, 17), 214_000m, cobros)]));

        var cuenta = dias.ViewModel.Elegido!.Cuenta;
        (cuenta.Fecha, cuenta.Horario, cuenta.Explicacion).ShouldBe(("Jueves 17 de diciembre", "No se abrió la caja", esperado));
        cuenta.Renglones.ShouldBeEmpty();
        (cuenta.Debia, cuenta.Contado, cuenta.TieneCuenta).ShouldBe(("", "", false));
    }

    [Fact]
    public async Task CajaDeAyerSinCerrar_DiceSinCerrar()
    {
        var dias = await DiasDePrueba.CargarAsync(new([Dia(21, 512_000m)], []));

        var fila = dias.ViewModel.Dias.ShouldHaveSingleItem();
        (fila.Titulo, fila.Detalle, fila.Estado.Texto).ShouldBe(("Debía haber $ 512.000", "Abierta a las 8:00 a.\u00a0m.", "Sin cerrar"));
        fila.Mes.Cuantos.ShouldBeEmpty();
        (fila.Cuenta.TieneCuenta, fila.Cuenta.Debia, fila.Cuenta.Contado).ShouldBe((true, "$ 512.000", ""));
    }

    // La de ayer que se cerró esta mañana: "8:00 a. m. a 9:00 a. m." diría otra cosa.
    [Fact]
    public async Task CerradaOtroDia_DiceCual()
    {
        var caja = Cerrada(21, 512_000m, 512_000m) with { Cerrada = A(9, 0) };
        var dias = await DiasDePrueba.CargarAsync(new([caja], []));

        dias.ViewModel.Elegido!.Cuenta.Horario.ShouldBe("De 8:00 a.\u00a0m. al martes 22 a las 9:00 a.\u00a0m.");
    }

    [Fact]
    public async Task LaDeHoy_SoloSaleSiYaEstaCerrada()
    {
        var dias = await DiasDePrueba.CargarAsync(new([Abierta().DeHoy!, .. DeLaMaqueta.Dias], []));
        dias.ViewModel.Dias[0].Dia.Day.ShouldBe(21);

        dias.Servicio.Historial = new([CerradaHoy().DeHoy!, .. DeLaMaqueta.Dias], []);
        await dias.ViewModel.CargarAsync();

        (dias.ViewModel.Dias[0].Dia, dias.ViewModel.Dias[0].Estado.Texto).ShouldBe((Hoy, "Faltaron $ 2.000"));
    }

    [Fact]
    public async Task SinNingunDia_ExplicaQueAunNoHayCajas()
    {
        var dias = await DiasDePrueba.CargarAsync(new([], []));

        dias.ViewModel.SinDias.ShouldBeTrue();
        dias.ViewModel.Elegido.ShouldBeNull();
        dias.ViewModel.PorQueNoHay.ShouldBe(
            "Todavía no hay cajas cerradas. Cuando cierre la primera, aquí verá si cuadró cada día.");
    }

    [Fact]
    public async Task SinDiasEnEsasFechas_NoDiceQueNuncaHubo()
    {
        var dias = await DiasDePrueba.CargarAsync();
        dias.Servicio.AlListar = (desde, _) => Task.FromResult(desde is null ? DeLaMaqueta : new HistorialDeCaja([], []));

        dias.ViewModel.Fechas.Seleccionado = Opcion(Periodo.MesAnterior);

        (dias.ViewModel.SinDias, dias.ViewModel.PorQueNoHay).ShouldBe((true, "No hay cajas en estas fechas."));
        dias.ViewModel.Elegido.ShouldBeNull();
    }

    [Fact]
    public async Task CambiarElPeriodo_ConservaElElegidoSiSigue()
    {
        var dias = await DiasDePrueba.CargarAsync();
        dias.Elegir(18);

        dias.ViewModel.Fechas.Seleccionado = Opcion(Periodo.EsteMes);

        dias.Servicio.Historiales[^1].ShouldBe((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));
        dias.ViewModel.Elegido!.Dia.Day.ShouldBe(18);
        dias.ViewModel.Dias.ShouldContain(dias.ViewModel.Elegido);

        dias.Servicio.Historial = new([Cerrada(16, 1m, 1m), Cerrada(15, 1m, 1m)], []);
        dias.ViewModel.Fechas.Seleccionado = Opcion(Periodo.EsteAnio);

        dias.ViewModel.Elegido!.Dia.Day.ShouldBe(16);
    }

    [Fact]
    public async Task VolverAEntrar_LeeOtraVezYConservaElElegido()
    {
        var dias = await DiasDePrueba.CargarAsync();
        dias.Elegir(19);
        dias.Servicio.Historial = new([Cerrada(19, 566_000m, 566_000m)], []);

        await dias.ViewModel.CargarAsync();

        (dias.ViewModel.Elegido!.Dia.Day, dias.ViewModel.Elegido.Estado.Texto).ShouldBe((19, "Cuadró"));
    }

    [Fact]
    public async Task AlPasarLaMedianoche_LeeOtraVezUnaSolaVez_YConservaElElegido()
    {
        var dias = await DiasDePrueba.CargarAsync(new([Abierta().DeHoy!, .. DeLaMaqueta.Dias], []));
        dias.Elegir(18);
        (await dias.ViewModel.RevisarElDiaAsync()).ShouldBeFalse();
        dias.Servicio.Historiales.Count.ShouldBe(1);

        dias.Reloj.Ahora = dias.Reloj.Ahora.AddDays(1);
        (await dias.ViewModel.RevisarElDiaAsync()).ShouldBeTrue();
        (await dias.ViewModel.RevisarElDiaAsync()).ShouldBeFalse();

        dias.Servicio.Historiales.Count.ShouldBe(2);
        (dias.ViewModel.Dias[0].Dia, dias.ViewModel.Dias[0].Estado.Texto).ShouldBe((Hoy, "Sin cerrar"));
        dias.ViewModel.Elegido!.Dia.Day.ShouldBe(18);
    }

    [Fact]
    public async Task SiDosLecturasSeCruzan_QuedaElUltimoPeriodo()
    {
        var dias = await DiasDePrueba.CargarAsync();
        var lenta = new TaskCompletionSource<HistorialDeCaja>();
        dias.Servicio.AlListar = (_, _) => lenta.Task;
        dias.ViewModel.Fechas.Seleccionado = Opcion(Periodo.EsteMes);
        dias.Servicio.AlListar = (_, _) => Task.FromResult(new HistorialDeCaja([Cerrada(2, 1m, 1m)], []));
        dias.ViewModel.Fechas.Seleccionado = Opcion(Periodo.EsteAnio);

        lenta.SetResult(DeLaMaqueta);

        dias.ViewModel.Dias.ShouldHaveSingleItem().Dia.Day.ShouldBe(2);
        dias.ViewModel.Fechas.Periodo.ShouldBe(Periodo.EsteAnio);
    }

    [Fact]
    public async Task Lectura_DiceElDiaYComoQuedo()
    {
        var dias = await DiasDePrueba.CargarAsync();

        dias.ViewModel.Dias[1].Lectura.ShouldBe(
            "Sábado 19 de diciembre, contó $ 561.000, faltaron $ 5.000, Di vueltas de más a un cliente");
        dias.ViewModel.Dias[3].Lectura.ShouldBe("Jueves 17 de diciembre, efectivo del día $ 214.000, sin caja, No se abrió la caja");
    }

    [Fact]
    public async Task SeLlegaDesdeCaja_YSeVuelveAElla()
    {
        var caja = new CajaDePrueba();
        caja.ViewModel.VerDiasAnterioresCommand.Execute(null);
        caja.Navegador.Pagina.ShouldBe(typeof(DiasDeCajaPage));

        var dias = await DiasDePrueba.CargarAsync();
        dias.ViewModel.VolverCommand.Execute(null);
        dias.Navegador.Pagina.ShouldBe(typeof(CajaPage));
    }

    private static OpcionDePeriodo Opcion(Periodo periodo) => Periodos.Opciones.Single(o => o.Periodo == periodo);
}
