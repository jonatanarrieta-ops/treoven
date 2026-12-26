using System.Windows.Controls;
using Ivranoq.Desktop.Tests.Dobles;
using static Ivranoq.Desktop.Tests.Dobles.ArbolVisual;
using static Ivranoq.Desktop.Tests.Dobles.TextosDibujados;

namespace Ivranoq.Desktop.Tests.Ventas.Vender;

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
