using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Treoven.Application.Ventas;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Tests.Ventas.Lista;
using Treoven.Desktop.Ventas.Lista;
using Treoven.Desktop.Ventas.Recibos;
using Treoven.Domain.Configuracion;
using static Treoven.Desktop.Tests.Dobles.ArbolVisual;
using static Treoven.Desktop.Tests.Dobles.TextosDibujados;
using static Treoven.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Treoven.Desktop.Tests.Ventas.Recibos;

[Collection(nameof(AplicacionDePrueba))]
public sealed class PanelDeReciboTests(AplicacionDePrueba aplicacion)
{
    private const decimal Millones = 12_500_000m;

    private static readonly PagoRegistrado Primero = Abono(new DateTime(2026, 12, 14, 17, 0, 0), "Transferencia");
    private static readonly PagoRegistrado Segundo = Abono(new DateTime(2026, 12, 15, 8, 0, 0), "Nequi");
    private static readonly string[] DelPie = ["Registrar abono", "Recibo", "Corregir", "Anular"];

    private readonly ConsultaFalsa _consulta = new()
    {
        Pagos = [PagoVigente(PagoCinco, new DateTime(2026, 12, 14, 9, 0, 0), Millones, "Efectivo", Efectivo), Primero, Segundo],
        AlLeer = v => v with { Bruto = 4 * Millones, Saldo = Millones, Comision = 5_000_000m },
    };

    private readonly RecibosFalsos _recibos = new();

    [Theory]
    [InlineData(434)]
    [InlineData(364)]
    public void ConMillonesYTresPagos_SeVeTodoYElPieCabeEnUnRenglon(double alto) => ConElDetalle((panel, detalle) =>
    {
        detalle.VerReciboCommand.Execute(Segundo);
        AplicacionDePrueba.Esperar();

        var recibo = Descendientes<PanelDeRecibo>(panel).Single();
        EstanCompletos(recibo, "Recibo de abono N° 2-2", "Tirilla", "Media carta", "Copiar para WhatsApp", "Abrir", "En la carpeta");
        SeLeeEntero(recibo, Texto(recibo, "El abono de hoy: pagó $\u00a012.500.000 y debe $\u00a012.500.000"));

        var pie = DelPie.Select(nombre => Descendientes<Button>(panel).Single(b =>
            b.IsVisible && Equals(b.Content, nombre) && AutomationProperties.GetName(b).Length == 0)).ToList();
        pie.Select(b => b.TranslatePoint(default, panel).Y).Distinct().ShouldHaveSingleItem();
        foreach (var boton in pie)
        {
            EstaCompleto(panel, Descendientes<TextBlock>(boton).Single());
            boton.TranslatePoint(new Point(boton.ActualWidth, boton.ActualHeight), panel).ShouldSatisfyAllConditions(
                p => p.X.ShouldBeLessThanOrEqualTo(panel.ActualWidth), p => p.Y.ShouldBeLessThanOrEqualTo(panel.ActualHeight));
        }
    }, alto);

    [Fact]
    public void CadaAbono_LlevaSuEnlaceEnteroYConNombrePropio() => ConElDetalle((panel, detalle) =>
    {
        var enlaces = Enlaces(panel);
        enlaces.Select(b => b.CommandParameter).ShouldBe([Primero, Segundo]);
        foreach (var enlace in enlaces)
        {
            AutomationProperties.GetName(enlace).ShouldBe("Recibo del abono de $ 12.500.000");
            EstaCompleto(panel, Descendientes<TextBlock>(enlace).Single());
            enlace.BringIntoView();
            AplicacionDePrueba.Esperar();
            MarcoDeFoco.EstaCompleto(enlace, panel);
        }

        enlaces[0].Focus();
        Teclado.Presionar(Key.Enter);
        detalle.Formularios.Recibo.Titulo.ShouldBe("Recibo de abono N° 2-1");
    });

    [Fact]
    public void ConElReciboAbierto_ElMarcoDeFocoDeCadaPagoSaleEntero() => ConElDetalle((panel, detalle) =>
    {
        detalle.VerReciboCommand.Execute(null);
        AplicacionDePrueba.Esperar();
        Descendientes<ScrollViewer>(panel).Single(s => s.Name == "Desplazamiento").ScrollableHeight.ShouldBeGreaterThan(0);

        var enlaces = Enlaces(panel);
        foreach (var enlace in enlaces.Concat(enlaces.AsEnumerable().Reverse()))
        {
            enlace.Focus().ShouldBeTrue();
            AplicacionDePrueba.Esperar();
            MarcoDeFoco.EstaCompleto(enlace, panel);
        }
    });

    // Si el pago se moviera debajo del puntero, al soltar el botón ya no estaría ahí y el clic se perdería.
    [Fact]
    public void ConElReciboAbierto_ElClicEnUnPagoNoLoMueve() => ConElDetalle((panel, detalle) =>
    {
        detalle.VerReciboCommand.Execute(null);
        AplicacionDePrueba.Esperar();
        var zona = Descendientes<ScrollViewer>(panel).Single(s => s.Name == "Desplazamiento");
        var enlaces = Enlaces(panel);
        var anular = Descendientes<Button>(panel).First(b => b.IsVisible && AutomationProperties.GetName(b) == "Anular el abono de $ 12.500.000");

        foreach (var boton in enlaces.Append(anular))
        {
            zona.ScrollToTop();
            AplicacionDePrueba.Esperar();
            var arriba = boton.TranslatePoint(default, zona).Y;

            // A medio ver en el borde de abajo, donde acercarlo lo movería.
            zona.ScrollToVerticalOffset(arriba + (boton.ActualHeight / 2) - zona.ViewportHeight);
            AplicacionDePrueba.Esperar();
            double antes = zona.VerticalOffset;

            Raton.Presionar(boton);
            AplicacionDePrueba.Esperar();

            boton.IsKeyboardFocused.ShouldBeTrue();
            zona.VerticalOffset.ShouldBe(antes);
        }

        enlaces[0].Focus();
        AplicacionDePrueba.Esperar();
        MarcoDeFoco.EstaCompleto(enlaces[0], panel);
    });

    [Fact]
    public void MientrasSeCrea_LoDiceSinQuitarElFocoNiMoverElPanelAlTerminar()
    {
        var demora = new TaskCompletionSource();
        _recibos.Demora = demora.Task;
        ConElDetalle((panel, detalle) =>
        {
            detalle.VerReciboCommand.Execute(null);
            AplicacionDePrueba.Esperar();
            var recibo = Descendientes<PanelDeRecibo>(panel).Single();
            var copiar = Descendientes<Button>(recibo).First();
            copiar.Focus();
            Teclado.Presionar(Key.Enter);
            AplicacionDePrueba.Esperar();

            var creando = Texto(recibo, "Creando el recibo…");
            SeLeeEntero(recibo, creando);
            copiar.IsKeyboardFocused.ShouldBeTrue();
            var (alto, color) = (recibo.ActualHeight, creando.Foreground);

            demora.SetResult();
            AplicacionDePrueba.Esperar();
            var copiado = Texto(recibo, "Copiado. Péguelo en el chat con Ctrl + V.");
            copiado.Foreground.ShouldNotBe(color);
            recibo.ActualHeight.ShouldBe(alto);
            copiar.IsKeyboardFocused.ShouldBeTrue();
        });
    }

    [Fact]
    public void ElegirTirillaAntesDeQueLlegueAjustes_SeRespeta()
    {
        var ajustes = new TaskCompletionSource();
        _recibos.Configuracion.Lectura = ajustes.Task;
        _recibos.Configuracion.Formato = FormatoDeRecibo.MediaCarta;
        ConElDetalle((panel, detalle) =>
        {
            detalle.VerReciboCommand.Execute(null);
            AplicacionDePrueba.Esperar();
            var tirilla = Descendientes<RadioButton>(panel).Single(b => Equals(b.Content, "Tirilla"));
            tirilla.IsChecked.ShouldBe(true);
            tirilla.Focus();
            Teclado.Presionar(Key.Enter);

            ajustes.SetResult();
            AplicacionDePrueba.Esperar();

            tirilla.IsChecked.ShouldBe(true);
            detalle.Formularios.Recibo.EsTirilla.ShouldBeTrue();
        });
    }

    [Fact]
    public void SinPoderLeerAjustes_SeLeeEnteroPorQueYElPieCabe()
    {
        _recibos.Configuracion.Lectura = Task.FromException(new InvalidOperationException());
        ConElDetalle(
            (panel, detalle) =>
            {
                detalle.VerReciboCommand.Execute(Segundo);
                AplicacionDePrueba.Esperar();

                var recibo = Descendientes<PanelDeRecibo>(panel).Single();
                SeLeeEntero(recibo, Texto(recibo, detalle.Formularios.Recibo.Mensaje));
                var anular = Descendientes<Button>(panel).Single(b => b.IsVisible && Equals(b.Content, "Anular"));
                anular.TranslatePoint(new Point(0, anular.ActualHeight), panel).Y.ShouldBeLessThanOrEqualTo(panel.ActualHeight);
            },
            alto: 364);
    }

    [Fact]
    public void SinPoderGuardarElPdf_SeLeeEnteroPorQueYElPieCabe()
    {
        _recibos.Error = new IOException();
        ConElDetalle(
            (panel, detalle) =>
            {
                detalle.VerReciboCommand.Execute(Segundo);
                detalle.Formularios.Recibo.AbrirCommand.Execute(null);
                AplicacionDePrueba.Esperar();

                var recibo = Descendientes<PanelDeRecibo>(panel).Single();
                SeLeeEntero(recibo, Texto(recibo, detalle.Formularios.Recibo.Mensaje));
                EstanCompletos(recibo, "Copiar para WhatsApp", "Abrir", "En la carpeta");
                var anular = Descendientes<Button>(panel).Single(b => b.IsVisible && Equals(b.Content, "Anular"));
                anular.TranslatePoint(new Point(0, anular.ActualHeight), panel).Y.ShouldBeLessThanOrEqualTo(panel.ActualHeight);
            },
            alto: 364);
    }

    [Fact]
    public void Formatos_LosLectoresDePantallaDicenDeQueSon() => ConElDetalle((panel, detalle) =>
    {
        detalle.VerReciboCommand.Execute(null);
        AplicacionDePrueba.Esperar();

        var nombres = new List<string>();
        foreach (var formato in Descendientes<RadioButton>(Descendientes<PanelDeRecibo>(panel).Single()))
        {
            formato.Focus();
            nombres.Add(LectorDePantalla.NombreDelEnfocado());
        }

        nombres.ShouldBe(["Formato del recibo: tirilla", "Formato del recibo: media carta"]);
    });

    [Fact]
    public void AlAbrirse_RecibeElFoco_YSeUsaConElTecladoSinPerderlo()
    {
        var demora = new TaskCompletionSource();
        _recibos.Demora = demora.Task;
        ConElDetalle((panel, detalle) =>
        {
            detalle.VerReciboCommand.Execute(null);
            AplicacionDePrueba.Esperar();
            var recibo = Descendientes<PanelDeRecibo>(panel).Single();
            recibo.IsKeyboardFocusWithin.ShouldBeTrue();

            Teclado.Presionar(Key.Right);
            detalle.Formularios.Recibo.EsMediaCarta.ShouldBeTrue();
            MarcoDeFoco.EstaCompleto((FrameworkElement)Keyboard.FocusedElement, panel);

            Teclado.Presionar(Key.Tab);
            var copiar = Descendientes<Button>(recibo).First();
            copiar.IsKeyboardFocused.ShouldBeTrue();
            MarcoDeFoco.EstaCompleto(copiar, panel);
            Teclado.Presionar(Key.Enter);
            Teclado.Presionar(Key.Enter);
            demora.SetResult();
            AplicacionDePrueba.Esperar();

            copiar.IsKeyboardFocused.ShouldBeTrue();
            _recibos.Pedidos.ShouldBe([(VentaDos, null, FormatoDeRecibo.MediaCarta)]);
            Texto(recibo, "Copiado. Péguelo en el chat con Ctrl + V.").IsVisible.ShouldBeTrue();
        });
    }

    [Fact]
    public void SiFalla_ElMensajeSeLeeEnteroYConOtroColor() => ConElDetalle((panel, detalle) =>
    {
        detalle.VerReciboCommand.Execute(null);
        detalle.Formularios.Recibo.CopiarCommand.Execute(null);
        AplicacionDePrueba.Esperar();
        var recibo = Descendientes<PanelDeRecibo>(panel).Single();
        var bien = Texto(recibo, detalle.Formularios.Recibo.Mensaje).Foreground;

        _recibos.Error = new IOException();
        detalle.Formularios.Recibo.CopiarCommand.Execute(null);
        AplicacionDePrueba.Esperar();

        var mensaje = Texto(recibo, detalle.Formularios.Recibo.Mensaje);
        SeLeeEntero(recibo, mensaje);
        mensaje.Foreground.ShouldNotBe(bien);
    });

    [Fact]
    public void Botones_LosLectoresDePantallaDicenQueHacen() => ConElDetalle((panel, detalle) =>
    {
        detalle.VerReciboCommand.Execute(null);
        AplicacionDePrueba.Esperar();

        var nombres = new List<string>();
        foreach (var boton in Descendientes<Button>(Descendientes<PanelDeRecibo>(panel).Single()))
        {
            boton.Focus();
            nombres.Add(LectorDePantalla.NombreDelEnfocado());
        }

        nombres.ShouldBe(["Copiar para WhatsApp", "Abrir el recibo", "Mostrar el recibo en la carpeta"]);
    });

    private static List<Button> Enlaces(DependencyObject panel) =>
        [.. Descendientes<Button>(panel).Where(b => b.IsVisible && Equals(b.Content, "Recibo") && b.CommandParameter is PagoRegistrado)];

    private static TextBlock Texto(DependencyObject panel, string texto) =>
        Descendientes<TextBlock>(panel).Single(t => t.IsVisible && t.Text == texto);

    private static PagoRegistrado Abono(DateTime fecha, string metodo) =>
        PagoVigente(Guid.CreateVersion7(), fecha, Millones, metodo, Transferencia);

    private void ConElDetalle(Action<PanelDetalleDeVenta, DetalleVentaViewModel> prueba, double alto = 434) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var detalle = new DetalleVentaViewModel(
            _consulta,
            new Lista.VentasFalsas(),
            new CobrosFalsos(),
            new Lista.ImagenesFalsas(),
            new DialogosFalsos(),
            _recibos.ViewModel(),
            new RelojFijo(new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5))));
        var panel = new PanelDetalleDeVenta { DataContext = detalle, Width = 382, Height = alto };
        panel.SetResourceReference(Control.FontFamilyProperty, "FuenteInterfaz");
        var ventana = new Window { Content = panel, Width = 500, Height = 600 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            detalle.CargarAsync(VentaDos).IsCompleted.ShouldBeTrue();
            AplicacionDePrueba.Esperar();
            prueba(panel, detalle);
        }
        finally
        {
            ventana.Close();
        }
    });
}
