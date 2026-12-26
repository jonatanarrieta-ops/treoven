using System.Globalization;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Tests.Common;

public sealed class PeriodoElegidoTests
{
    private readonly RelojAjustable _reloj = new(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.FromHours(-5)));
    private readonly PeriodoElegido _periodo;
    private int _avisos;

    public PeriodoElegidoTests()
    {
        _periodo = new PeriodoElegido(_reloj, Periodos.Opciones, Periodo.EsteMes);
        _periodo.Cambio += (_, _) => _avisos++;
    }

    [Fact]
    public void PeriodoElegido_AlCrearse_TraeElInicialYLasFechasDelMesHastaHoy()
    {
        _periodo.Seleccionado!.Periodo.ShouldBe(Periodo.EsteMes);
        _periodo.EligeFechas.ShouldBeFalse();
        _periodo.Desde.ShouldBe(new DateTime(2026, 12, 1));
        _periodo.Hasta.ShouldBe(new DateTime(2026, 12, 22));
        _periodo.Rango.ShouldBe((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));
    }

    [Fact]
    public void PeriodoElegido_AlElegirOtraOpcion_AvisaUnaVezConElRangoNuevo()
    {
        (DateOnly?, DateOnly?) visto = default;
        _periodo.Cambio += (_, _) => visto = _periodo.Rango;

        _periodo.Seleccionado = Opcion(Periodo.MesAnterior);

        _avisos.ShouldBe(1);
        visto.ShouldBe((new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)));
    }

    [Fact]
    public void PeriodoElegido_ConRango_SoloAvisaSiCambianLasFechas()
    {
        _periodo.Desde = new DateTime(2026, 12, 5);
        _avisos.ShouldBe(0, "Las fechas a mano no cuentan hasta que se eligen.");

        _periodo.Seleccionado = Opcion(Periodo.Rango);
        _periodo.EligeFechas.ShouldBeTrue();
        _avisos.ShouldBe(1);

        _periodo.Desde = new DateTime(2026, 12, 5, 8, 0, 0);
        _avisos.ShouldBe(1, "Es el mismo día.");

        _periodo.Hasta = new DateTime(2026, 12, 10);
        _avisos.ShouldBe(2);
        _periodo.Rango.ShouldBe((new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 10)));
    }

    [Fact]
    public void Rango_ConLasFechasAlReves_VieneOrdenadoYNoSeTocaLoEscrito()
    {
        _periodo.ElegirRango(new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 5));

        _periodo.Rango.ShouldBe((new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 20)));
        _periodo.Desde.ShouldBe(new DateTime(2026, 12, 20));
        _periodo.Hasta.ShouldBe(new DateTime(2026, 12, 5));

        _periodo.Hasta = null;
        _periodo.Rango.ShouldBe((new DateOnly(2026, 12, 20), null));
    }

    [Theory]
    [InlineData("0202-01-15")]
    [InlineData("1202-01-15")]
    [InlineData("1999-12-31")]
    [InlineData("2101-01-01")]
    [InlineData("9999-12-31")]
    public void Fecha_FueraDe2000A2100_NoSeEntiendeYQuedaLaAnterior(string escrita)
    {
        _periodo.ElegirRango(new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 20));
        var fecha = DateTime.Parse(escrita, CultureInfo.InvariantCulture);

        _periodo.Desde = fecha;
        _periodo.Hasta = fecha;

        _periodo.Advertencia.ShouldBe(FechasEnTexto.NoEntendida);
        _periodo.Rango.ShouldBe((new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 20)));
        _avisos.ShouldBe(0);

        _periodo.Desde = new DateTime(2000, 1, 1);
        _periodo.Advertencia.ShouldBeEmpty();
        _periodo.Hasta = new DateTime(2100, 12, 31);
        _periodo.Rango.ShouldBe((new DateOnly(2000, 1, 1), new DateOnly(2100, 12, 31)));
        _avisos.ShouldBe(2);
    }

    [Fact]
    public void Advertencia_SeQuitaAlElegirOtroPeriodo()
    {
        _periodo.ElegirRango(new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 20));
        _periodo.AvisarFechaNoEntendida();
        _periodo.Advertencia.ShouldBe(FechasEnTexto.NoEntendida);

        _periodo.Seleccionado = Opcion(Periodo.Hoy);

        _periodo.Advertencia.ShouldBeEmpty();
    }

    [Fact]
    public void PeriodoElegido_ConElMismoRangoEnOtraOpcion_NoAvisa()
    {
        _periodo.Hasta = new DateTime(2026, 12, 31);

        _periodo.Seleccionado = Opcion(Periodo.Rango);

        _avisos.ShouldBe(0);
    }

    [Fact]
    public void PeriodoElegido_AlSoltarseLaLista_NoAvisa()
    {
        _periodo.Seleccionado = Opcion(Periodo.MesAnterior);
        _avisos = 0;

        _periodo.Seleccionado = null;

        _avisos.ShouldBe(0);
        _periodo.Rango.ShouldBe((new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)));

        _periodo.Seleccionado = Opcion(Periodo.MesAnterior);
        _avisos.ShouldBe(0);
    }

    [Fact]
    public void PeriodoElegido_Elegir_NoAvisa()
    {
        _periodo.Elegir(Periodo.Todo);

        _periodo.Seleccionado!.Periodo.ShouldBe(Periodo.Todo);
        _periodo.Rango.ShouldBe((null, null));
        _avisos.ShouldBe(0);

        _periodo.Seleccionado = Opcion(Periodo.Hoy);
        _avisos.ShouldBe(1);
    }

    [Fact]
    public void PeriodoElegido_ElegirRango_PoneLasFechasSinAvisar()
    {
        _periodo.ElegirRango(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 15));

        _periodo.EligeFechas.ShouldBeTrue();
        _periodo.Desde.ShouldBe(new DateTime(2026, 10, 1));
        _periodo.Hasta.ShouldBe(new DateTime(2026, 10, 15));
        _avisos.ShouldBe(0);
    }

    [Fact]
    public void PeriodoElegido_SiCambiaElMes_ComparaConLoQueHoySignificaCadaOpcion()
    {
        _reloj.Ahora = new DateTimeOffset(2027, 1, 2, 8, 0, 0, TimeSpan.FromHours(-5));

        _periodo.Seleccionado = Opcion(Periodo.MesAnterior);

        _avisos.ShouldBe(1);
        _periodo.Rango.ShouldBe((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));
    }

    private static OpcionDePeriodo Opcion(Periodo periodo) => Periodos.Opciones.Single(o => o.Periodo == periodo);

    private sealed class RelojAjustable(DateTimeOffset ahora) : TimeProvider
    {
        public DateTimeOffset Ahora { get; set; } = ahora;

        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("Colombia", TimeSpan.FromHours(-5), null, null);

        public override DateTimeOffset GetUtcNow() => Ahora.ToUniversalTime();
    }
}
