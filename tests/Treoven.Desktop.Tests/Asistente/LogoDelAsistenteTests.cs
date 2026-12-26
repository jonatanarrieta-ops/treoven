using System.Windows.Controls;
using Treoven.Application.Configuracion;
using Treoven.Desktop.Ajustes;
using Treoven.Desktop.Asistente;
using Treoven.Desktop.Common;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Domain.Configuracion;
using Microsoft.Extensions.Logging.Abstractions;
using static Treoven.Desktop.Tests.Dobles.ArbolVisual;

namespace Treoven.Desktop.Tests.Asistente;

[Collection(nameof(AplicacionDePrueba))]
public sealed class LogoDelAsistenteTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void AntesDeTenerNombre_MuestraElLogoDelPrograma_YDespuesElEmblemaDeLaTienda() => aplicacion.Ejecutar(() =>
    {
        var recursos = System.Windows.Application.Current.Resources;
        object anterior = recursos["MarcaDelNegocio"];
        var configuracion = new ConfiguracionFalsa();
        var marca = new MarcaDelNegocio(configuracion, new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance);
        recursos["MarcaDelNegocio"] = marca;
        var dialogos = new DialogosFalsos();
        var ventana = new VentanaAsistente(
            new AsistenteViewModel(
                new AccesoFalso(), new AsistenteFalso(), marca, new LogoViewModel(marca, dialogos), new ColoresViewModel(marca),
                new DatosDelReciboViewModel()),
            dialogos);
        try
        {
            AplicacionDePrueba.Mostrar(ventana);
            SeVen(ventana).ShouldBe((true, false));

            configuracion.Identidad = new IdentidadDelNegocio("Moda Urbana", RutaDelLogo: null, Paleta.Petroleo);
            marca.CargarAsync().IsCompletedSuccessfully.ShouldBeTrue();
            AplicacionDePrueba.Esperar();

            SeVen(ventana).ShouldBe((false, true));
        }
        finally
        {
            dialogos.Confirmar = true;
            ventana.Close();
            recursos["MarcaDelNegocio"] = anterior;
        }
    });

    private static (bool Programa, bool Tienda) SeVen(VentanaAsistente ventana) =>
        (Descendientes<Image>(ventana).Any(i => i.IsVisible && i.Source == LogoDelPrograma.Imagen),
            Descendientes<EmblemaDelNegocio>(ventana).Any(e => e.IsVisible));
}
