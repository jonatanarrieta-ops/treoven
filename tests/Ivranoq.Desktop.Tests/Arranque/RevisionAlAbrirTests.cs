using System.Globalization;
using Ivranoq.Application.Common;
using Ivranoq.Desktop.Arranque;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Desktop.Tests.Ventas.Lista;

namespace Ivranoq.Desktop.Tests.Arranque;

public sealed class RevisionAlAbrirTests : IConsultaDelUltimoRegistro
{
    private readonly DialogosFalsos _dialogos = new();
    private readonly RelojFijo _reloj = new(new DateTimeOffset(2026, 12, 15, 8, 5, 0, TimeSpan.FromHours(-5)));
    private DateTime? _ultimo;
    private long? _libres = 1024L * 1024 * 1024;

    public RevisionAlAbrirTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");

    [Theory]
    [InlineData(null)]
    [InlineData("2026-12-14 18:00")]
    [InlineData("2026-11-01 18:00")]
    public async Task FechaCreible_NoPregunta(string? ultimo)
    {
        _ultimo = ultimo is null ? null : DateTime.Parse(ultimo, CultureInfo.InvariantCulture);

        await RevisarAsync();

        (_dialogos.Preguntas, _dialogos.Avisos).ShouldBe((0, 0));
    }

    [Fact]
    public async Task FechaAnteriorALoUltimo_PreguntaDiciendoLasDos()
    {
        _ultimo = new DateTime(2026, 12, 20, 18, 10, 0);

        await RevisarAsync();

        _dialogos.UltimoMensaje!.Replace('\u00a0', ' ').Replace('\u202f', ' ').ShouldBe(
            "El computador dice que es martes 15 de diciembre de 2026, 8:05 a. m., y lo último que se anotó en Ivranoq es del " +
            "domingo 20 de diciembre de 2026, 6:10 p. m.\n\n¿Son correctas la fecha y la hora del computador?");
        _dialogos.Avisos.ShouldBe(0);
    }

    [Fact]
    public async Task SiDiceQueNo_ExplicaComoCorregirla()
    {
        _ultimo = new DateTime(2022, 12, 15);
        _dialogos.Confirmar = false;

        await RevisarAsync();

        _dialogos.UltimoAviso!.ShouldContain("Fecha y hora");
    }

    [Fact]
    public async Task PocoEspacio_AvisaCuantoQuedaYQueHacer()
    {
        _libres = 820L * 1024 * 1024;

        await RevisarAsync();

        _dialogos.Avisos.ShouldBe(1);
        _dialogos.UltimoAviso!.ShouldContain("820 MB");
        _dialogos.UltimoAviso!.ShouldContain("papelera");
    }

    [Fact]
    public async Task SinSaberElEspacio_NoAvisa()
    {
        _libres = null;

        await RevisarAsync();

        _dialogos.Avisos.ShouldBe(0);
    }

    public Task<DateTime?> LeerAsync(CancellationToken cancellationToken = default) => Task.FromResult(_ultimo);

    private Task RevisarAsync() => new RevisionAlAbrir(this, _dialogos, _reloj).HacerAsync(_libres);
}
