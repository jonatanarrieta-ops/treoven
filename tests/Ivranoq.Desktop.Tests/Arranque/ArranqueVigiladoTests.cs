using Ivranoq.Desktop.Arranque;

namespace Ivranoq.Desktop.Tests.Arranque;

public sealed class ArranqueVigiladoTests
{
    [Fact]
    public async Task SinErrores_NoAvisaNiCierra()
    {
        bool llamado = false;

        await ArranqueVigilado.EjecutarAsync(() => Task.CompletedTask, _ => llamado = true, () => llamado = true);

        llamado.ShouldBeFalse();
    }

    [Fact]
    public async Task SinMemoria_AvisaYCierra()
    {
        Exception? avisado = null;
        bool cerrado = false;

        await ArranqueVigilado.EjecutarAsync(
            () => Task.FromException(new InsufficientMemoryException()), ex => avisado = ex, () => cerrado = true);

        avisado.ShouldBeOfType<InsufficientMemoryException>();
        cerrado.ShouldBeTrue();
    }

    [Fact]
    public async Task SiNiSiquieraSePuedeAvisar_CierraIgual()
    {
        bool cerrado = false;

        await Should.ThrowAsync<InsufficientMemoryException>(() => ArranqueVigilado.EjecutarAsync(
            () => throw new InvalidOperationException(), _ => throw new InsufficientMemoryException(), () => cerrado = true));

        cerrado.ShouldBeTrue();
    }
}
