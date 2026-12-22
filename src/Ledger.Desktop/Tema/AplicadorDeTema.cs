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
    // Los grises de texto de WPF-UI son negro translúcido, y WPF con aceleración de video dibuja el texto translúcido
    // más claro de lo debido. Aquí están los mismos grises ya opacos; el terciario va más oscuro que el original, que
    // no llegaba al contraste AA.
    private static readonly Color TextoPrincipal = Color.FromRgb(0x1B, 0x1B, 0x1B);
    private static readonly Color TextoSecundario = Color.FromRgb(0x61, 0x61, 0x61);
    private static readonly Color TextoTerciario = Color.FromRgb(0x68, 0x68, 0x68);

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
        diccionarios[tema] = CrearTemaClaro(colores);
    }

    private static ThemesDictionary CrearTemaClaro(ColoresDePaleta colores)
    {
        var tema = new ThemesDictionary { Theme = ApplicationTheme.Light };
        var principal = (Color)tema["TextFillColorPrimary"];
        var secundario = (Color)tema["TextFillColorSecondary"];

        // Cada control tiene sus propias brochas (ButtonForeground, LabelForeground…) con estos mismos grises: se
        // cambian por su color y no por su nombre, para que no quede ninguna por fuera.
        foreach (var clave in tema.Keys.Cast<object>().ToList())
        {
            if (tema[clave] is SolidColorBrush brocha)
            {
                if (brocha.Color == principal)
                {
                    tema[clave] = Brocha(TextoPrincipal);
                }
                else if (brocha.Color == secundario)
                {
                    tema[clave] = Brocha(TextoSecundario);
                }
            }
        }

        // El gris terciario también lo usan bordes y barras de desplazamiento, que no son texto: solo cambia este.
        tema["TextFillColorTertiaryBrush"] = Brocha(TextoTerciario);

        // WPF-UI aclara el botón principal con transparencia y la letra blanca pierde contraste: aquí se oscurece.
        tema["AccentButtonBackgroundPointerOver"] = Brocha(Mezclar(colores.Principal, colores.Oscuro));
        tema["AccentButtonBackgroundPressed"] = Brocha(colores.Oscuro);

        // Las páginas y los campos de fecha toman el color, no la brocha.
        tema["TextFillColorPrimary"] = TextoPrincipal;
        return tema;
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
        recursos["BrochaGraficaTenue"] = Brocha(colores.Tenue);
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
