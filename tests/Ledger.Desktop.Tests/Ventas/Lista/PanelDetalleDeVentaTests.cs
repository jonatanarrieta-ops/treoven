using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Lista;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ledger.Desktop.Tests.Ventas.Lista;

// El detalle con el ancho que le queda en una ventana de 900 x 600.
[Collection(nameof(AplicacionDePrueba))]
public sealed class PanelDetalleDeVentaTests(AplicacionDePrueba aplicacion)
{
    private const double AnchoEn900 = 382;

    private static readonly DateTimeOffset Ahora = new(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5));

    private static readonly string[] Cifras =
    [
        "$ 125.250.000", "Pagado $ 125.250.000", "Falta $ 125.250.000", "Comisión (12,5 %)", "$ 31.312.500", "$ 219.187.500", "$ 250.500.000",
        "Saldar $ 125.250.000", "Guardar abono", "Corregir", "Anular",
    ];

    private readonly ConsultaFalsa _consulta = new();
    private readonly CobrosFalsos _cobros = new();

    [Fact]
    public void SaldoMuyGrande_NingunaCifraSeCorta()
    {
        _consulta.AlLeer = v => v with
        {
            Cliente = "Luisa Fernanda Pérez Castañeda de los Ríos",
            Bruto = 250_500_000m,
            Saldo = 125_250_000m,
            PorcentajeComision = 12.5m,
            Comision = 31_312_500m,
            Lineas = [new LineaVendida(Guid.CreateVersion7(), "Chaqueta de cuero legítimo forrada en lana", 1, 125_250_000m, null)],
        };

        ConElPanel((panel, detalle) =>
        {
            detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
            AplicacionDePrueba.Esperar();

            var textos = Descendientes<TextBlock>(panel).Where(t => t.IsVisible).ToList();
            foreach (string cifra in Cifras)
            {
                var encontrados = textos.Where(t => t.Text == cifra).ToList();
                encontrados.ShouldNotBeEmpty(cifra);
                foreach (var texto in encontrados)
                {
                    texto.ActualWidth.ShouldBeGreaterThanOrEqualTo(AnchoNatural(texto) - 0.5, cifra);
                    texto.TranslatePoint(new Point(texto.ActualWidth, 0), panel).X.ShouldBeLessThanOrEqualTo(panel.ActualWidth, cifra);
                }
            }
        });
    }

    [Fact]
    public void AbrirUnFormulario_LoDejaListoParaEscribir() => ConElPanel((panel, detalle) =>
    {
        detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        AplicacionDePrueba.Esperar();

        var campo = Descendientes<TextBox>(panel).Single(t => AutomationProperties.GetName(t) == "Cuánto abona");
        campo.IsKeyboardFocusWithin.ShouldBeTrue();
        Descendientes<FormularioDeCorreccion>(panel).Single().IsVisible.ShouldBeFalse();
    });

    [Fact]
    public void AlCorregirElCliente_ElCampoDiceSuNombre() => ConElPanel((panel, detalle) =>
    {
        detalle.AbrirCommand.Execute(FormularioDeVenta.Correccion);
        AplicacionDePrueba.Esperar();
        Descendientes<ComboBox>(panel).Single(c => c.IsVisible && c.IsEditable).Focus();

        LectorDePantalla.NombreDelEnfocado().ShouldBe("Cliente");
    });

    // Como quien presiona Intro dos veces: el segundo llega antes de que la pantalla quite el foco del botón ya escondido.
    [Fact]
    public void GuardarDosVecesSeguidas_NoRepiteElAbonoNiTapaElAviso() => ConElPanel((panel, detalle) =>
    {
        detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        detalle.Formularios.Abono.Monto = "20.000";
        AplicacionDePrueba.Esperar();
        var guardar = Descendientes<Button>(panel).Single(b => Equals(b.Content, "Guardar abono"));
        guardar.Focus();

        Intro(panel);
        Intro(panel);
        _cobros.Llamadas.ShouldBe(1);
        detalle.Aviso.Mensaje.ShouldBe("Abono registrado.");

        // Y el foco queda en los botones del pie, sin que otro Intro se lleve el aviso.
        AplicacionDePrueba.Esperar();
        ((Button)Keyboard.FocusedElement).Content.ShouldBe("Registrar abono");
        Intro(panel);
        detalle.Aviso.EstaVisible.ShouldBeTrue();
        detalle.Aviso.Mensaje.ShouldBe("Abono registrado.");
    });

    [Fact]
    public void CerrarseUnFormularioConOtraVentanaEncima_NoIntentaQuitarleElFoco() => ConElPanel((panel, detalle) =>
    {
        detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        detalle.Formularios.Abono.Monto = "20.000";
        AplicacionDePrueba.Esperar();

        var corregir = Descendientes<Button>(panel).Single(b => b.Content is "Corregir");
        AplicacionDePrueba.ConOtraVentanaEncima(corregir, () => detalle.RegistrarAbonoCommand.Execute(null));

        detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Ninguno);
    });

    // Al volver a leer la venta, sus líneas y pagos son iguales a los de antes, pero los controles son otros.
    [Fact]
    public void DespuesDeGuardar_LosLectoresDePantallaVenLasLineasYLosPagos()
    {
        LineaVendida[] lineas = [new(Guid.CreateVersion7(), "Libreta larga", 2, 48_000m, "abc")];
        _consulta.AlLeer = v => v with { Lineas = lineas };

        ConElPanel((panel, detalle) =>
        {
            var ventana = Window.GetWindow(panel);
            var antes = LectorDePantalla.Leer(ventana, "Desplazamiento");

            detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
            detalle.Formularios.Abono.Monto = "20.000";
            detalle.RegistrarAbonoCommand.Execute(null);
            AplicacionDePrueba.Esperar();

            _cobros.Llamadas.ShouldBe(1);
            var despues = LectorDePantalla.Leer(ventana, "Desplazamiento");
            despues.Where(e => e.EsBoton && e.SeVe).Select(e => e.Nombre)
                .ShouldBe(["Ver la foto de Libreta larga", "Anular el abono de $ 26.000"]);
            despues.ShouldBe(antes);
            despues.ShouldAllBe(e => !e.Nombre.Contains('{'));
        });
    }

    [Fact]
    public void ElegirOtraVenta_LaMuestraDesdeArriba() => ConElPanel((panel, detalle) =>
    {
        var desplazamiento = Descendientes<ScrollViewer>(panel).Single(s => s.Name == "Desplazamiento");
        desplazamiento.ScrollToEnd();
        AplicacionDePrueba.Esperar();
        desplazamiento.VerticalOffset.ShouldBeGreaterThan(0);

        detalle.CargarAsync(VentaUno).IsCompleted.ShouldBeTrue();
        AplicacionDePrueba.Esperar();

        detalle.Venta!.Id.ShouldBe(VentaUno);
        desplazamiento.VerticalOffset.ShouldBe(0);
    }, alto: 300);

    // 434 es el alto del panel en una ventana de 900 x 600, y 364 el que le queda con un aviso de dos líneas.
    [Theory]
    [InlineData(434, FormularioDeVenta.Ninguno)]
    [InlineData(434, FormularioDeVenta.Abono, "Guardar abono", "Saldar $ 125.250.000")]
    [InlineData(434, FormularioDeVenta.Correccion, "Guardar cambios", "Guardar comisión")]
    [InlineData(434, FormularioDeVenta.Anulacion, "Anular venta")]
    [InlineData(364, FormularioDeVenta.Ninguno)]
    [InlineData(364, FormularioDeVenta.Abono, "Guardar abono", "Saldar $ 125.250.000")]
    [InlineData(364, FormularioDeVenta.Correccion, "Guardar cambios", "Guardar comisión")]
    [InlineData(364, FormularioDeVenta.Anulacion, "Anular venta")]
    public void EnUnaVentaLarga_LasAccionesYLosBotonesDelFormularioSeVenSinDesplazarse(
        double alto, FormularioDeVenta formulario, params string[] botones)
    {
        _consulta.AlLeer = v => v with { Saldo = 125_250_000m, Lineas = [.. Enumerable.Repeat(v.Lineas[0], 8)] };

        ConElPanel((panel, detalle) =>
        {
            panel.Height = alto;
            detalle.AbrirCommand.Execute(formulario);
            AplicacionDePrueba.Esperar();

            foreach (string nombre in botones.Concat(["Registrar abono", "Corregir", "Anular"]))
            {
                var boton = Descendientes<Button>(panel).Single(b => b.IsVisible && Equals(b.Content, nombre));
                SeVeCompleto(boton, panel).ShouldBeTrue(nombre);
            }
        });
    }

    [Fact]
    public void Tabulador_RecorreElPanelDeArribaAbajo() => ConElPanel((panel, detalle) =>
    {
        detalle.AbrirCommand.Execute(FormularioDeVenta.Anulacion);
        AplicacionDePrueba.Esperar();

        panel.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        var recorrido = new List<string>();
        for (int i = 0; i < 8; i++)
        {
            var elemento = (FrameworkElement)Keyboard.FocusedElement;
            string nombre = AutomationProperties.GetName(elemento);
            recorrido.Add(nombre.Length > 0 ? nombre : (string)((Button)elemento).Content);
            elemento.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        }

        recorrido.ShouldBe(
        [
            "Ver la foto de Libreta larga", "Anular el abono de $ 26.000", "Motivo de la anulación", "Anular venta",
            "Registrar abono", "Recibo", "Corregir", "Anular",
        ]);
    });

    // La lista desplegable escribe en el ViewModel al vaciarse y al llenarse.
    [Fact]
    public void Corregir_MuestraLosDatosDeLaVentaYNoLosCambia() => ConElPanel((_, detalle) =>
    {
        detalle.AbrirCommand.Execute(FormularioDeVenta.Correccion);
        AplicacionDePrueba.Esperar();

        detalle.Formularios.Correccion.TieneCambios.ShouldBeFalse();
        detalle.Formularios.Correccion.Cliente.ShouldBe("Laura");
    });

    [Fact]
    public void Foto_SoloSePuedeAmpliarSiLaHay()
    {
        _consulta.AlLeer = v => v with { Lineas = [v.Lineas[0], v.Lineas[0] with { Producto = "Termo", ImagenId = null }] };

        ConElPanel((panel, _) => Descendientes<Button>(panel)
            .Where(b => b.Content is FotoDeProducto)
            .Select(b => (AutomationProperties.GetName(b), b.IsEnabled))
            .ShouldBe([("Ver la foto de Libreta larga", true), ("Ver la foto de Termo", false)]));
    }

    [Fact]
    public void VentaAnulada_SoloOfreceSuReciboYNoDiceQueFalta()
    {
        _consulta.AlLeer = v => v with
        {
            Anulada = true, FechaAnulacion = new DateTime(2026, 12, 15, 9, 30, 0), MotivoAnulacion = "Devolvió el producto",
        };

        ConElPanel((panel, _) =>
        {
            var textos = Descendientes<TextBlock>(panel).Where(t => t.IsVisible).Select(t => t.Text).ToList();
            textos.ShouldContain("Anulada · Hoy, 9:30 a.\u00a0m.");
            textos.ShouldContain("Devolvió el producto");
            textos.ShouldNotContain("Saldo pendiente");
            Descendientes<Button>(panel).Where(b => b.IsVisible && b.Content is string).Select(b => b.Content).ShouldBe(["Recibo"]);
        });
    }

    private void ConElPanel(Action<PanelDetalleDeVenta, DetalleVentaViewModel> prueba, double alto = 600) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var detalle = new DetalleVentaViewModel(
            _consulta, new VentasFalsas(), _cobros, new ImagenesFalsas(), new DialogosFalsos(), new RecibosFalsos().ViewModel(), new RelojFijo(Ahora));
        var panel = new PanelDetalleDeVenta { DataContext = detalle, Width = AnchoEn900 };
        panel.SetResourceReference(Control.FontFamilyProperty, "FuenteInterfaz");
        var ventana = new Window { Content = panel, Width = 500, Height = alto };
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

    private static void Intro(PanelDetalleDeVenta panel) => ((UIElement)Keyboard.FocusedElement).RaiseEvent(
        new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(panel)!, 0, Key.Enter) { RoutedEvent = Keyboard.KeyDownEvent });

    // Dentro del panel y de lo que muestra cada zona que se desplaza.
    private static bool SeVeCompleto(FrameworkElement elemento, FrameworkElement panel)
    {
        for (DependencyObject? padre = elemento; padre is not null; padre = VisualTreeHelper.GetParent(padre))
        {
            if (padre is ScrollViewer or PanelDetalleDeVenta)
            {
                var zona = (FrameworkElement)padre;
                var marco = elemento.TransformToAncestor(zona).TransformBounds(new Rect(elemento.RenderSize));
                if (marco.Top < -0.5 || marco.Bottom > zona.ActualHeight + 0.5)
                {
                    return false;
                }
            }

            if (padre == panel)
            {
                return true;
            }
        }

        return false;
    }

    private static double AnchoNatural(TextBlock texto)
    {
        var copia = new TextBlock
        {
            Text = texto.Text, FontFamily = texto.FontFamily, FontSize = texto.FontSize, FontWeight = texto.FontWeight,
        };
        copia.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return copia.DesiredSize.Width;
    }
}
