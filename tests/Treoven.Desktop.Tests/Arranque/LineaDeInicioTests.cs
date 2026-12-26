using Treoven.Desktop.Arranque;

namespace Treoven.Desktop.Tests.Arranque;

public sealed class LineaDeInicioTests
{
    private const long UnGiga = 1024L * 1024 * 1024;

    [Fact]
    public void DiceVersionesBitsYEspacio()
    {
        string version = typeof(App).Assembly.GetName().Version!.ToString(3);

        LineaDeInicio.Texto(5 * UnGiga / 2).ShouldBe(
            $"Ivranoq {version} de {(Environment.Is64BitProcess ? 64 : 32)} bits, en Windows {Environment.OSVersion.Version} de " +
            $"{(Environment.Is64BitOperatingSystem ? 64 : 32)} bits, con 2.5 GB libres");
    }

    [Fact]
    public void SinSaberElEspacio_LoDice() => LineaDeInicio.Texto(null).ShouldEndWith("con espacio libre desconocido");
}
