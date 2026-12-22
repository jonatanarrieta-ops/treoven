using System.Windows;
using System.Windows.Media;
using Ledger.Domain.Configuracion;
using Wpf.Ui.Appearance;
using Wpf.Ui.Markup;

namespace Ledger.Desktop.Tema;

public interface IAplicadorDeTema
{
    void Aplicar(Paleta paleta);
}

// Cambia la paleta con las ventanas abiertas: lo que usa estos recursos con DynamicResource se repinta solo.
public sealed class AplicadorDeTema : IAplicadorDeTema
{
    public void Aplicar(Paleta paleta)
    {
        var recursos = System.Windows.Application.Current.Resources;
        var colores = Paletas.De(paleta);

        EscribirBrochas(recursos, colores);

        // Se fijan los cuatro tonos para que el botón principal salga exactamente del color de la paleta; con un solo
        // color WPF-UI lo oscurece en el tema claro.
        ApplicationAccentColorManager.Apply(
            colores.Principal, colores.Principal, Mezclar(colores.Principal, colores.Oscuro), colores.Oscuro);

        // WPF-UI deja sus brochas ya creadas con el acento anterior: un diccionario nuevo las vuelve a crear.
        var diccionarios = recursos.MergedDictionaries;
        int tema = diccionarios.IndexOf(diccionarios.OfType<ThemesDictionary>().Single());
        diccionarios[tema] = new ThemesDictionary { Theme = ApplicationTheme.Light };
    }

    private static void EscribirBrochas(ResourceDictionary recursos, ColoresDePaleta colores)
    {
        var principal = Brocha(colores.Principal);
        var oscuro = Brocha(colores.Oscuro);
        var suave = Brocha(colores.Suave);

        recursos["BrochaMarca"] = principal;
        recursos["BrochaGraficaPrincipal"] = principal;
        recursos["BrochaEncabezadoTabla"] = principal;
        recursos["BrochaMarcaOscuro"] = oscuro;
        recursos["TonoMarcaIcono"] = oscuro;
        recursos["BrochaMarcaSuave"] = suave;
        recursos["TonoMarcaFondo"] = suave;
        recursos["BrochaGraficaSecundaria"] = Brocha(colores.Claro);
        recursos["BrochaFilaElegida"] = Brocha(colores.FilaElegida);

        // Termina en el oscuro: hacia el claro el texto blanco no se leería.
        var degradado = new LinearGradientBrush(colores.Principal, colores.Oscuro, new Point(0, 0), new Point(1, 1));
        degradado.Freeze();
        recursos["DegradadoMarca"] = degradado;
    }

    private static SolidColorBrush Brocha(Color color)
    {
        var brocha = new SolidColorBrush(color);
        brocha.Freeze();
        return brocha;
    }

    private static Color Mezclar(Color a, Color b) =>
        Color.FromRgb((byte)((a.R + b.R) / 2), (byte)((a.G + b.G) / 2), (byte)((a.B + b.B) / 2));
}
