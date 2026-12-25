using System.Windows.Controls;
using Ledger.Desktop.Tests.Dobles;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Dobles.TextosDibujados;

namespace Ledger.Desktop.Tests.Ventas.Vender;

[Collection(nameof(AplicacionDePrueba))]
public sealed class ClienteDeMostradorTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void SinCliente_ElCobroLoLlamaIgualQueLasVentas_YSeLeeEntero() =>
        PantallaDeVender.Abrir(aplicacion, new VentasFalsas(), new ProductosFalsos(), (marco, _) =>
        {
            Descendientes<TextBlock>(marco).Any(t => t.IsVisible && t.Text == "Cliente de mostrador").ShouldBeTrue();
            EstanCompletos(marco, "Cliente de mostrador");
        });
}
