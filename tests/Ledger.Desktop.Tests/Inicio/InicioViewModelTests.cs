using Ledger.Desktop.Inicio;

namespace Ledger.Desktop.Tests.Inicio;

public sealed class InicioViewModelTests
{
    [Theory]
    [InlineData(6, "Buenos días")]
    [InlineData(11, "Buenos días")]
    [InlineData(12, "Buenas tardes")]
    [InlineData(18, "Buenas tardes")]
    [InlineData(19, "Buenas noches")]
    [InlineData(0, "Buenas noches")]
    public void Saludo_DependeDeLaHora(int hora, string esperado) =>
        InicioViewModel.SaludoSegunLaHora(hora).ShouldBe(esperado);
}
