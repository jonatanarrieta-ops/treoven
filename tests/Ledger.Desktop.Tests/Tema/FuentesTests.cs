using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Ledger.Desktop.Tests.Dobles;

namespace Ledger.Desktop.Tests.Tema;

[Collection(nameof(AplicacionDePrueba))]
public class FuentesTests(AplicacionDePrueba aplicacion)
{
    private const string Espanol = "áéíóúüñÁÉÍÓÚÜÑ¿¡$°…";

    private static readonly FontWeight[] PesosDeInterfaz = [FontWeights.Normal, FontWeights.Medium, FontWeights.SemiBold];

    [Fact]
    public void Interfaz_TieneLosTresPesos() => aplicacion.Ejecutar(() =>
    {
        foreach (var peso in PesosDeInterfaz)
        {
            Glifos("FuenteInterfaz", peso);
        }
    });

    [Fact]
    public void Cifras_TieneSemiBold() => aplicacion.Ejecutar(() => Glifos("FuenteCifras", FontWeights.SemiBold));

    // El título de Vender y los montos del total, con su signo.
    [Fact]
    public void Vitrina_TieneExtraBoldYLosCaracteresQueUsa() => aplicacion.Ejecutar(() =>
    {
        var mapa = Glifos("FuenteVitrina", FontWeights.ExtraBold, "Bricolage Grotesque").CharacterToGlyphMap;

        (Espanol + "0123456789.,").Where(c => !mapa.ContainsKey(c)).ShouldBeEmpty();
    });

    [Fact]
    public void Interfaz_TieneLosCaracteresDelEspanol() => aplicacion.Ejecutar(() =>
    {
        foreach (var peso in PesosDeInterfaz)
        {
            var mapa = Glifos("FuenteInterfaz", peso).CharacterToGlyphMap;

            Espanol.Where(c => !mapa.ContainsKey(c)).ShouldBeEmpty($"peso {peso}");
        }
    });

    [Fact]
    public void LosDigitosDeInterfaz_MidenLoMismo() => aplicacion.Ejecutar(() =>
    {
        foreach (var peso in PesosDeInterfaz)
        {
            var glifos = Glifos("FuenteInterfaz", peso);

            "0123456789".Select(c => glifos.AdvanceWidths[glifos.CharacterToGlyphMap[c]]).Distinct()
                .ShouldHaveSingleItem($"peso {peso}");
        }
    });

    // Las ventanas emergentes no cuelgan de ninguna ventana: no heredan su fuente.
    [Fact]
    public void Emergentes_UsanLaFuenteDeInterfaz() => aplicacion.Ejecutar(() =>
    {
        var campo = new Wpf.Ui.Controls.TextBox();
        var ventana = new Window { Content = campo, Width = 300, Height = 200 };
        var globo = new ToolTip { Content = "Ayuda", PlacementTarget = campo };
        var menuDelCampo = campo.ContextMenu.ShouldNotBeNull();
        var menu = new ContextMenu { Items = { "Copiar" }, PlacementTarget = campo };
        var dialogo = new Wpf.Ui.Controls.MessageBox { Title = "Aviso", Content = "Mensaje" };
        AplicacionDePrueba.Mostrar(ventana);
        AplicacionDePrueba.Mostrar(dialogo);
        try
        {
            globo.IsOpen = true;
            menu.IsOpen = true;
            AplicacionDePrueba.Esperar();

            var esperada = System.Windows.Application.Current.FindResource("FuenteInterfaz");
            foreach (var emergente in new Control[] { globo, menu, menuDelCampo, dialogo })
            {
                emergente.FontFamily.ShouldBe(esperada, emergente.GetType().Name);
            }
        }
        finally
        {
            globo.IsOpen = false;
            menu.IsOpen = false;
            // La caja de WPF-UI no admite Close.
            dialogo.Hide();
            ventana.Close();
        }
    });

    private static GlyphTypeface Glifos(string recurso, FontWeight peso, string familiaEsperada = "IBM Plex")
    {
        var familia = System.Windows.Application.Current.FindResource(recurso).ShouldBeOfType<FontFamily>();
        var tipo = new Typeface(familia, FontStyles.Normal, peso, FontStretches.Normal);

        tipo.TryGetGlyphTypeface(out var glifos).ShouldBeTrue(recurso);
        // Si la fuente no cargara, WPF usaría otra sin avisar; si faltara el peso, lo imitaría.
        glifos.Win32FamilyNames.Values.ShouldAllBe(n => n.StartsWith(familiaEsperada, StringComparison.Ordinal));
        glifos.StyleSimulations.ShouldBe(StyleSimulations.None, $"{recurso} {peso}");
        glifos.Weight.ShouldBe(peso, recurso);
        return glifos;
    }
}
