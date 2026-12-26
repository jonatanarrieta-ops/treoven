using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Xml.Linq;
using Treoven.Desktop.Common;
using Treoven.Desktop.Tests.Common;
using Treoven.Desktop.Tests.Dobles;

namespace Treoven.Desktop.Tests.Arranque;

// La aplicación de prueba repite a mano los recursos de App.xaml. Si faltara uno allá, solo se notaría al abrir el programa.
[Collection(nameof(AplicacionDePrueba))]
public sealed class RecursosDeAppTests(AplicacionDePrueba aplicacion)
{
    private static readonly XName Clave = XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml");

    private static readonly XElement Recursos =
        XDocument.Load(Path.Combine(Repositorio.Raiz(), "src", "Treoven.Desktop", "App.xaml"))
            .Descendants().First(e => e.Name.LocalName == "ResourceDictionary");

    [Fact]
    public void LosDiccionarios_SonLosMismosYEnElMismoOrden() => aplicacion.Ejecutar(() =>
    {
        var deApp = Recursos.Elements().Single(e => e.Name.LocalName == "ResourceDictionary.MergedDictionaries").Elements()
            .Select(e => (string?)e.Attribute("Source") ?? e.Name.LocalName);

        System.Windows.Application.Current.Resources.MergedDictionaries.Select(Nombre).ShouldBe(deApp);
    });

    [Fact]
    public void LosDemasRecursos_SonLosMismos() => aplicacion.Ejecutar(() =>
    {
        var deApp = Recursos.Elements().Where(e => e.Attribute(Clave) is not null)
            .Select(e => ((string)e.Attribute(Clave)!, e.Name.LocalName));

        // Los colores y la marca los pone el programa al abrir, no App.xaml.
        var recursos = System.Windows.Application.Current.Resources;
        recursos.Keys.OfType<string>().Where(k => recursos[k] is not (Color or Brush or MarcaDelNegocio))
            .Select(k => (k, recursos[k].GetType().Name))
            .ShouldBe(deApp, ignoreOrder: true);
    });

    private static string Nombre(ResourceDictionary diccionario) =>
        diccionario.GetType() == typeof(ResourceDictionary)
            ? diccionario.Source.OriginalString.Split(";component/")[^1]
            : diccionario.GetType().Name;
}
