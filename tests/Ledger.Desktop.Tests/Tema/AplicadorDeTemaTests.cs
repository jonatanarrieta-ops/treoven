using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tema;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Configuracion;
using Wpf.Ui.Controls;
using Wpf.Ui.Markup;

namespace Ledger.Desktop.Tests.Tema;

[Collection(nameof(AplicacionDePrueba))]
public class AplicadorDeTemaTests(AplicacionDePrueba aplicacion)
{
    private const double ContrasteMinimo = 4.5;

    private static readonly string[] GrisesDeTexto =
    [
        "TextFillColorPrimaryBrush", "TextFillColorSecondaryBrush", "TextFillColorTertiaryBrush",
        "TextControlPlaceholderForeground",
    ];

    private static readonly string[] ColoresDeEstado = ["SystemFillColorCautionBrush", "SystemFillColorSuccessBrush"];

    private static readonly string[] Filas = ["uno", "dos"];

    [Fact]
    public void Aplicar_CadaPaleta_RepintaLoQueYaEstaAbierto() => aplicacion.Ejecutar(() =>
    {
        var diccionarios = System.Windows.Application.Current.Resources.MergedDictionaries;
        int cantidad = diccionarios.Count;
        var boton = new Wpf.Ui.Controls.Button { Content = "Guardar", Appearance = ControlAppearance.Primary };
        var borde = new Border { Height = 40 };
        borde.SetResourceReference(Border.BackgroundProperty, "BrochaMarca");
        var ventana = new Window { Content = new StackPanel { Children = { boton, borde } }, Width = 300, Height = 200 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            foreach (var p in Paletas.Todas)
            {
                Aplicar(p.Paleta);

                Color(boton.Background).ShouldBe(p.Principal, p.Nombre);
                Color(borde.Background).ShouldBe(p.Principal, p.Nombre);
                diccionarios.Count.ShouldBe(cantidad, p.Nombre);
            }
        }
        finally
        {
            ventana.Close();
        }
    });

    // El texto translúcido se ve más claro en la pantalla que en estas pruebas: solo sirve comprobar que no lo hay.
    [Fact]
    public void Aplicar_CadaPaleta_DejaLosTextosOpacosYLegibles() => aplicacion.Ejecutar(() =>
    {
        var claves = System.Windows.Application.Current.Resources.MergedDictionaries.OfType<ThemesDictionary>().Single()
            .Keys.OfType<string>().Where(EsDeTexto).ToList();
        claves.ShouldContain("TextFillColorTertiaryBrush");
        claves.ShouldContain("ButtonForeground");
        claves.ShouldContain("TextControlPlaceholderForeground");

        foreach (var p in Paletas.Todas)
        {
            Aplicar(p.Paleta);

            foreach (var clave in claves)
            {
                var color = Color(Recurso<Brush>(clave));
                color.A.ShouldBe(byte.MaxValue, $"{clave} en {p.Nombre}");
            }

            Color[] fondos = [Colors.White, Color(Recurso<Brush>("BrochaFondoContenido")), p.FilaElegida];
            foreach (var clave in GrisesDeTexto)
            {
                foreach (var fondo in fondos)
                {
                    PaletasTests.Contraste(Color(Recurso<Brush>(clave)), fondo)
                        .ShouldBeGreaterThanOrEqualTo(ContrasteMinimo, $"{clave} sobre {fondo} en {p.Nombre}");
                }
            }
        }
    });

    [Fact]
    public void Aplicar_OtraPaleta_CambiaElTextoYaAbiertoPorUnoOpaco() => aplicacion.Ejecutar(() =>
    {
        var pagina = new Page { Content = new System.Windows.Controls.TextBlock { Text = "Hola" } };
        FrameworkElement[] textos =
        [
            new Wpf.Ui.Controls.TextBlock { Text = "Hola", Appearance = TextColor.Secondary },
            new Label { Content = "Hola" },
            new System.Windows.Controls.CheckBox { Content = "Hola" },
            new System.Windows.Controls.ComboBox(),
            new DatePicker(),
            new Wpf.Ui.Controls.TextBox { PlaceholderText = "Hola" },
            new Wpf.Ui.Controls.Button { Content = "Hola" },
            new Frame { Content = pagina },
        ];
        var panel = new StackPanel();
        foreach (var texto in textos)
        {
            panel.Children.Add(texto);
        }

        var ventana = new Window { Content = panel, Width = 300, Height = 500 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            Aplicar(Paleta.Vino);

            foreach (var texto in textos.Append(pagina).Where(t => t is not Frame))
            {
                Color((Brush)texto.GetValue(System.Windows.Documents.TextElement.ForegroundProperty)).A
                    .ShouldBe(byte.MaxValue, texto.GetType().Name);
            }
        }
        finally
        {
            ventana.Close();
        }
    });

    [Fact]
    public void FilaElegida_SePintaConElColorDeLaPaleta() => aplicacion.Ejecutar(() =>
    {
        Aplicar(Paleta.Vino);
        var tabla = new System.Windows.Controls.DataGrid { ItemsSource = Filas, IsReadOnly = true };
        var ventana = new Window { Content = tabla, Width = 300, Height = 200 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            tabla.SelectedIndex = 1;
            AplicacionDePrueba.Esperar();

            var fila = (DataGridRow)tabla.ItemContainerGenerator.ContainerFromIndex(1);
            var fondo = (Border)VisualTreeHelper.GetChild(fila, 0);
            Color(fondo.Background).ShouldBe(Paletas.De(Paleta.Vino).FilaElegida);
        }
        finally
        {
            ventana.Close();
        }
    });

    [Fact]
    public void FilaElegida_EnCadaPaleta_DejaLeerLosEstadosYSeDistingue() => aplicacion.Ejecutar(() =>
    {
        foreach (var p in Paletas.Todas)
        {
            Aplicar(p.Paleta);

            var fila = Color(Recurso<Brush>("BrochaFilaElegida"));
            foreach (var clave in ColoresDeEstado)
            {
                PaletasTests.Contraste(Color(Recurso<Brush>(clave)), fila)
                    .ShouldBeGreaterThanOrEqualTo(ContrasteMinimo, $"{clave} en {p.Nombre}");
            }

            // Las demás filas son blancas; la que tiene el ratón encima, del gris de "resaltada".
            Math.Min(fila.R, Math.Min(fila.G, fila.B)).ShouldBeLessThanOrEqualTo((byte)240, p.Nombre);
            fila.ShouldNotBe(Color(Recurso<Brush>("BrochaFilaResaltada")), p.Nombre);
        }
    });

    [Fact]
    public void BotonPrincipal_EnCadaPaleta_SeLeeConElRatonEncimaYPresionado() => aplicacion.Ejecutar(() =>
    {
        var boton = new Wpf.Ui.Controls.Button { Content = "Guardar", Appearance = ControlAppearance.Primary };
        var ventana = new Window { Content = boton, Width = 300, Height = 200 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            foreach (var p in Paletas.Todas)
            {
                Aplicar(p.Paleta);

                foreach (var (texto, fondo, estado) in Estados(boton))
                {
                    fondo.A.ShouldBe(byte.MaxValue, $"{estado} en {p.Nombre}");
                    PaletasTests.Contraste(texto, fondo)
                        .ShouldBeGreaterThanOrEqualTo(ContrasteMinimo, $"{estado} en {p.Nombre}");
                }

                Estados(boton).Select(e => e.Fondo).ShouldBeUnique();
            }
        }
        finally
        {
            ventana.Close();
        }
    });

    // Tonos arma el nombre del recurso al pintar: si falta, WPF no avisa y el ícono sale negro.
    [Theory]
    [MemberData(nameof(TodosLosTonos))]
    public void CadaTono_TieneSuFondoYSuIcono(Tono tono) => aplicacion.Ejecutar(() =>
    {
        Aplicar(Paleta.Petroleo);
        var fondo = new Border();
        var icono = new Wpf.Ui.Controls.SymbolIcon();

        Tonos.Pintar(fondo, icono, tono);

        fondo.Background.ShouldBe(Recurso<Brush>($"Tono{tono}Fondo"));
        icono.Foreground.ShouldBe(Recurso<Brush>($"Tono{tono}Icono"));
    });

    public static TheoryData<Tono> TodosLosTonos() => [.. Enum.GetValues<Tono>()];

    private static (Color Texto, Color Fondo, string Estado)[] Estados(Wpf.Ui.Controls.Button boton) =>
    [
        (Color(boton.Foreground), Color(boton.Background), "En reposo"),
        (Color(boton.Foreground), Color(boton.MouseOverBackground.ShouldNotBeNull()), "Con el ratón encima"),
        (Color(boton.PressedForeground), Color(boton.PressedBackground.ShouldNotBeNull()), "Presionado"),
    ];

    private static void Aplicar(Paleta paleta)
    {
        new AplicadorDeTema().Aplicar(paleta);
        AplicacionDePrueba.Esperar();
    }

    // Las de "desactivado" se quedan translúcidas a propósito, las blancas van sobre el color del negocio y las dos que
    // se excluyen por nombre son una flecha y una raya.
    private static bool EsDeTexto(string clave) =>
        clave is not ("ScrollBarButtonArrowForeground" or "NavigationViewItemSeparatorForeground")
        && (clave.Contains("Foreground", StringComparison.Ordinal)
            || clave.StartsWith("TextFillColor", StringComparison.Ordinal)
            || clave.StartsWith("TextPlaceholderColor", StringComparison.Ordinal))
        && !clave.Contains("Disabled", StringComparison.Ordinal)
        && Recurso<object>(clave) is SolidColorBrush { Color.R: < 128 };

    private static T Recurso<T>(string clave) =>
        System.Windows.Application.Current.FindResource(clave).ShouldBeAssignableTo<T>()!;

    // Con la opacidad de la brocha incluida: WPF-UI la usa en algunos botones.
    private static Color Color(Brush brocha)
    {
        var solida = brocha.ShouldBeOfType<SolidColorBrush>();
        var color = solida.Color;
        color.A = (byte)Math.Round(color.A * solida.Opacity);
        return color;
    }
}
