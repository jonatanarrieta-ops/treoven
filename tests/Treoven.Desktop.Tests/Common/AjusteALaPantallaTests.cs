using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Treoven.Desktop.Common;
using Treoven.Desktop.Seguridad;
using Treoven.Desktop.Tests.Dobles;
using Wpf.Ui.Controls;
using static Treoven.Desktop.Tests.Dobles.ArbolVisual;
using Button = Wpf.Ui.Controls.Button;
using MessageBox = Wpf.Ui.Controls.MessageBox;

namespace Treoven.Desktop.Tests.Common;

[Collection(nameof(AplicacionDePrueba))]
public sealed class AjusteALaPantallaTests(AplicacionDePrueba aplicacion)
{
    // 1366 × 768 al 100 %, 1518 × 814 al 125 %, 1920 × 1080 al 150 %, 1366 × 768 al 125 % y al 150 %, sin la barra de tareas.
    private static readonly Size[] Pantallas = [new(1366, 728), new(1214, 603), new(1280, 672), new(1093, 566), new(911, 464)];

    public static TheoryData<Type> Todas => VentanasDelPrograma.Todas;

    public static MatrixTheoryData<Type, Size> TodasEnCadaPantalla => new(VentanasDelPrograma.Tipos, Pantallas);

    [Theory]
    [InlineData(1366, 728, 133, 14, 1100, 700)]
    [InlineData(1214, 603, 57, 0, 1100, 603)]
    [InlineData(1280, 672, 90, 0, 1100, 672)]
    [InlineData(1093, 566, 0, 0, 1093, 566)]
    public void LaVentanaPrincipal_QuedaEnteraYCentrada(
        double anchoUtil, double altoUtil, double x, double y, double ancho, double alto) =>
        AjusteALaPantalla.Ajustar(Centrada(1100, 700, new Rect(0, 0, anchoUtil, altoUtil)), new Rect(0, 0, anchoUtil, altoUtil))
            .ShouldBe(new Rect(x, y, ancho, alto));

    [Fact]
    public void EnLaSegundaPantalla_UsaElAreaDeEsa()
    {
        var segunda = new Rect(1920, -200, 1093, 566);

        AjusteALaPantalla.Ajustar(Centrada(1100, 700, segunda), segunda).ShouldBe(segunda);
        AjusteALaPantalla.Ajustar(new Rect(2900, 300, 420, 300), segunda).ShouldBe(new Rect(2593, 66, 420, 300));
    }

    [Theory]
    [MemberData(nameof(Todas))]
    public void TodaVentana_SeAjustaAlAbrirse(Type tipo) => aplicacion.Ejecutar(() =>
    {
        var (ventana, _) = VentanasDelPrograma.Crear(tipo);

        AjusteALaPantalla.GetActivo(ventana).ShouldBeTrue();
    });

    // Con EnsureHandle, Windows crea la ventana y le da su lugar, pero no la muestra.
    [Fact]
    public void AlAbrirse_CabeEnLaPantallaDeEsteEquipo() => aplicacion.Ejecutar(() =>
    {
        var ventana = new FluentWindow
        {
            Width = 9000,
            Height = 9000,
            MinWidth = 8000,
            MinHeight = 8000,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        new WindowInteropHelper(ventana).EnsureHandle();
        try
        {
            var area = SystemParameters.WorkArea;
            (ventana.Left, ventana.Top, ventana.Width, ventana.Height).ShouldBe((area.Left, area.Top, area.Width, area.Height));
        }
        finally
        {
            ventana.Close();
        }
    });

    [Fact]
    public void AlCrecerConUnAviso_SubeParaNoSalirse() => aplicacion.Ejecutar(() =>
    {
        var contenido = new Border { Height = 200 };
        var ventana = new FluentWindow
        {
            Width = 300,
            MinWidth = 0,
            MinHeight = 0,
            ResizeMode = ResizeMode.NoResize,
            SizeToContent = SizeToContent.Height,
            Content = contenido,
        };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            var area = SystemParameters.WorkArea;
            (ventana.Left, ventana.Top) = (area.Left, area.Bottom - 210);

            contenido.Height = 400;
            AplicacionDePrueba.Esperar();

            ventana.ActualHeight.ShouldBeGreaterThanOrEqualTo(400);
            EstaEn(area, ventana);
        }
        finally
        {
            ventana.Close();
        }
    });

    [Theory]
    [MemberData(nameof(TodasEnCadaPantalla))]
    public void EnCadaEstado_CabeConSuBarraYSuBotonPrincipal(Type tipo, Size pantalla) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var (ventana, cambios) = VentanasDelPrograma.Crear(tipo);
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            var area = new Rect(new Point(-9000, -9000), pantalla);
            foreach (var cambio in cambios.Prepend(() => { }))
            {
                cambio();
                AplicacionDePrueba.Esperar();
                AjusteALaPantalla.Acomodar(ventana, area);
                AplicacionDePrueba.Esperar();

                EstaEn(area, ventana);
                SeVeEntero(Descendientes<TitleBar>(ventana).Single(), ventana);
                // En la de acceso los botones siguen a cada formulario, y en la pantalla más baja se llega a ellos deslizando.
                foreach (var boton in Descendientes<Button>(ventana).Where(b => b.IsVisible && b.Appearance == ControlAppearance.Primary))
                {
                    if (ventana is VentanaAcceso)
                    {
                        boton.BringIntoView();
                        AplicacionDePrueba.Esperar();
                    }

                    SeVeEntero(boton, ventana);
                }
            }
        }
        finally
        {
            ventana.Close();
            AplicacionDePrueba.Esperar();
        }
    });

    [Fact]
    public void UnMensajeMuyLargo_CabeConSusBotones() => aplicacion.Ejecutar(() =>
    {
        var caja = new MessageBox
        {
            Title = "Aviso",
            Content = string.Join(' ', Enumerable.Repeat("Una advertencia muy larga.", 200)),
            CloseButtonText = "Aceptar",
        };
        AplicacionDePrueba.Mostrar(caja);
        try
        {
            // Los mensajes se centran solos en la pantalla principal, también en las pruebas.
            EstaEn(SystemParameters.WorkArea, caja);

            var area = new Rect(-9000, -9000, 1093, 566);
            AjusteALaPantalla.Acomodar(caja, area);
            AplicacionDePrueba.Esperar();

            EstaEn(area, caja);
            SeVeEntero(Descendientes<Button>(caja).Single(b => b.IsVisible && b.Content is "Aceptar"), caja);
        }
        finally
        {
            ((Window)caja).Close();
        }
    });

    private static Rect Centrada(double ancho, double alto, Rect area) =>
        new(area.X + ((area.Width - ancho) / 2), area.Y + ((area.Height - alto) / 2), ancho, alto);

    private static void EstaEn(Rect area, Window ventana)
    {
        // Windows redondea la ventana a puntos enteros de la pantalla.
        const double Redondeo = 1;
        area.Inflate(Redondeo, Redondeo);
        var lugar = new Rect(ventana.Left, ventana.Top, ventana.ActualWidth, ventana.ActualHeight);
        area.Contains(lugar).ShouldBeTrue($"{ventana.GetType().Name} quedó en {lugar}, fuera de {area}");
    }

    private static void SeVeEntero(FrameworkElement elemento, Window ventana)
    {
        for (DependencyObject? padre = VisualTreeHelper.GetParent(elemento); padre is not null; padre = VisualTreeHelper.GetParent(padre))
        {
            if (padre is ScrollContentPresenter or Window)
            {
                var marco = (FrameworkElement)padre;
                var lugar = elemento.TransformToAncestor(marco).TransformBounds(new Rect(elemento.RenderSize));
                new Rect(-0.5, -0.5, marco.ActualWidth + 1, marco.ActualHeight + 1).Contains(lugar)
                    .ShouldBeTrue($"{elemento} se sale de {marco} en {ventana.GetType().Name}: {lugar}");
            }
        }
    }
}
