using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Application.Caja;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;
using static Ledger.Desktop.Tests.Caja.CajaDePrueba;
using static Ledger.Desktop.Tests.Caja.PantallaDeCaja;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Dobles.TextosDibujados;

namespace Ledger.Desktop.Tests.Caja;

// 818 x 562 y 1018 x 662: lo que le queda a la página en ventanas de 900 x 600 y de 1100 x 700.
[Collection(nameof(AplicacionDePrueba))]
public sealed class CajaPageTests(AplicacionDePrueba aplicacion)
{
    private const decimal Millones = 12_500_000m;

    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void SinCerrar_NoCortaNingunaCifra(double ancho, double alto) => Abrir(
        aplicacion,
        SinCerrar() with { SinCerrar = Dia(21, Millones) },
        (marco, _) =>
        {
            EstanCompletos(marco, "La caja del lunes 21 quedó sin cerrar", "¿Con cuánta plata empieza hoy?", "Últimos días");
            SeVeTodo(marco, "$\u00a012.500.000");
            Con<TextBox>(marco, "Base").IsEnabled.ShouldBeFalse();
            Descendientes<Button>(marco).Where(b => b.IsVisible && b.Content is "Abrir caja" or "Meter o sacar plata" && b.IsVisible)
                .ShouldBeEmpty();
            CabeSinDeslizar(marco);
        },
        ancho,
        alto);

    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void SinAbrir_NoCortaNingunaCifra(double ancho, double alto) => Abrir(
        aplicacion,
        SinAbrir(new HechoDeCaja(A(8, 0), RubroDeCaja.Ventas, Money.De(Millones), NumeroDeVenta: 1)) with { BaseSugerida = Millones },
        (marco, caja) =>
        {
            caja.Servicio.Historial = new([Cerrada(16, Millones * 2, Millones)], []);
            caja.ViewModel.CargarAsync().IsCompletedSuccessfully.ShouldBeTrue();
            AplicacionDePrueba.Esperar();

            EstanCompletos(marco, "Martes 22 de diciembre, sin abrir", "Miércoles 16", "Faltaron $ 12.500.000");
            SeVeTodo(marco, "Hoy ya entraron $\u00a012.500.000");
            CabeEntero(Con<TextBox>(marco, "Base"), "12.500.000");
            CabeSinDeslizar(marco);
        },
        ancho,
        alto);

    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void Abierta_NoCortaNingunaCifra(double ancho, double alto) => Abrir(
        aplicacion,
        Abierta([.. Hechos.Select(h => h with { Valor = Money.De(h.Valor < Money.Cero ? -Millones : Millones) })], Millones)
            with { OtrosPagos = [new("Transferencia", Millones), new("Nequi", Millones), new("Daviplata", Millones)] },
        (marco, _) =>
        {
            Descendientes<TextBlock>(marco).Where(t => t.IsVisible && t.Text.Contains("$ ")).ToList()
                .ForEach(t => EstaCompleto(marco, t));
            EstanCompletos(marco, "Abierta hoy a las 8:12 a.\u00a0m.", "$ 37.500.000", "+$ 50.000.000", "Devolución");
            CabeSinDeslizar(marco);

            // Lo que va quedando no cabe en la ventana pequeña, y ahí tampoco lo tiene la maqueta.
            Descendientes<TextBlock>(Lista(marco)).Any(t => t.IsVisible && t.Text.StartsWith("van $ ", StringComparison.Ordinal))
                .ShouldBe(ancho > 1000);
        },
        ancho,
        alto);

    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void Cerrada_NoCortaNingunaCifra(double ancho, double alto)
    {
        var estado = CerradaHoy(0m, new string('n', 60) + " " + new string('m', 60));
        var cuenta = CuentaDeCaja.De(Money.De(Millones), []);
        estado = estado with
        {
            DeHoy = estado.DeHoy! with { Cuenta = cuenta, CuentaCorregida = CuentaDeCaja.De(Money.De(Millones + 1), []) },
        };
        Abrir(
            aplicacion,
            estado,
            (marco, _) =>
            {
                Descendientes<TextBlock>(marco).Where(t => t.IsVisible && t.Text == "$ 12.500.000").ToList()
                    .ForEach(t => EstaCompleto(marco, t));
                EstanCompletos(marco, "Martes 22 de diciembre, cerrada a las 7:15 p.\u00a0m.", "La caja de hoy está cerrada", "Faltaron", "$ 0");
                SeVeTodo(marco, "debía haber $\u00a012.500.001");
                CabeSinDeslizar(marco);
            },
            ancho,
            alto);
    }

    // Lo que se atenúa deja de tener contraste: solo se admite en el campo desactivado.
    [Fact]
    public void SinCerrar_LaPreguntaNoSeAtenua() => Abrir(aplicacion, SinCerrar(), (marco, _) =>
    {
        DependencyObject? parte = Descendientes<TextBlock>(marco).Single(t => t.Text == "¿Con cuánta plata empieza hoy?");
        for (; parte is not null; parte = System.Windows.Media.VisualTreeHelper.GetParent(parte))
        {
            (parte as UIElement)?.Opacity.ShouldBe(1);
        }
    });

    [Fact]
    public void Enter_AbreLaCajaYElFocoPasaALaApertura() => Abrir(aplicacion, SinAbrir(), (marco, caja) =>
    {
        caja.Servicio.AlHacer = _ => Abierta([]);
        Con<TextBox>(marco, "Base").Focus().ShouldBeTrue();

        Presionar(Key.Enter);

        caja.Servicio.Abiertas.ShouldBe([100_000m]);
        Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>().DataContext.ShouldBe(caja.ViewModel.Hechos[^1]);
    });

    [Fact]
    public void BaseNoEntendida_DejaElCursorEnElCampo() => Abrir(aplicacion, SinAbrir(), (marco, caja) =>
    {
        caja.ViewModel.Base = "cien";
        Boton(marco, "Abrir caja").Focus().ShouldBeTrue();

        Presionar(Key.Enter);

        var campo = Con<TextBox>(marco, "Base");
        (campo.IsKeyboardFocused, campo.SelectedText).ShouldBe((true, "cien"));
        Descendientes<Wpf.Ui.Controls.InfoBar>(marco).Single().IsOpen.ShouldBeTrue();
    });

    [Fact]
    public void VolverAAbrir_ConElTeclado_NoPierdeElFoco() => Abrir(aplicacion, CerradaHoy(), (marco, caja) =>
    {
        caja.Servicio.AlHacer = _ => Abierta();
        Boton(marco, "Volver a abrir").Focus().ShouldBeTrue();

        Presionar(Key.Enter);

        caja.Servicio.Reabiertas.ShouldBe(1);
        Lista(marco).IsKeyboardFocusWithin.ShouldBeTrue();
    });

    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void Lista_TieneUnaSolaParadaDeTab_YCadaFilaSuLectura(double ancho, double alto) => Abrir(
        aplicacion,
        Abierta(),
        (marco, caja) =>
        {
            Boton(marco, "Meter o sacar plata").Focus().ShouldBeTrue();
            Presionar(Key.Tab);
            var fila = Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>();
            fila.DataContext.ShouldBe(caja.ViewModel.Hechos[0]);
            MarcoDeFoco.EstaCompleto(fila, marco);
            Presionar(Key.Down);
            Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>().DataContext.ShouldBe(caja.ViewModel.Hechos[1]);
            Presionar(Key.Tab);
            Lista(marco).IsKeyboardFocusWithin.ShouldBeFalse();

            Descendientes<ListBoxItem>(Lista(marco)).ShouldAllBe(
                f => AutomationProperties.GetName(f) == ((FilaDeHecho)f.DataContext).Lectura);
        },
        ancho,
        alto);

    [Fact]
    public void ConMuchosHechos_SoloDibujaLosQueSeVen() => Abrir(
        aplicacion,
        Abierta([.. Enumerable.Range(0, 500).Select(i => Hechos[^1] with { NumeroDeVenta = 1000 - i })]),
        (marco, _) =>
        {
            Lista(marco).Items.Count.ShouldBe(501);
            Descendientes<ListBoxItem>(Lista(marco)).Count().ShouldBeInRange(5, 40);
            VirtualizingPanel.GetVirtualizationMode(Lista(marco)).ShouldBe(VirtualizationMode.Recycling);
        });

    // Con muchas formas de pago la columna se desliza, y el teclado también puede bajar en ella.
    [Fact]
    public void ConMuchasFormasDePago_LaColumnaSeDeslizaConElTeclado() => Abrir(
        aplicacion,
        Abierta() with { OtrosPagos = [.. Enumerable.Range(1, 14).Select(i => new OtroPago($"Método {i}", 1_000m))] },
        (marco, _) =>
        {
            var columna = Descendientes<ScrollViewer>(marco).Single(s => AutomationProperties.GetName(s) == "Debe haber en el cajón");
            columna.Focus().ShouldBeTrue();
            Presionar(Key.PageDown);
            columna.VerticalOffset.ShouldBeGreaterThan(0);
        },
        818,
        562);

    [Fact]
    public void AlReactivarLaVentanaOtroDia_LaCajaApareceSinCerrar() => Abrir(aplicacion, Abierta(), (marco, caja) =>
    {
        caja.Reloj.Ahora = caja.Reloj.Ahora.AddDays(1);
        caja.Servicio.Estado = SinAbrir() with { Hoy = Hoy.AddDays(1), SinCerrar = caja.Servicio.Estado.DeHoy };

        Reactivar(Window.GetWindow(marco));

        caja.ViewModel.Vista.ShouldBe(VistaDeCaja.SinCerrar);
    });

    // La ventana vive más que la página: una que ya no se ve no debe seguir leyendo.
    [Fact]
    public void AlSalirDeLaPagina_YaNoEscuchaALaVentana() => Abrir(aplicacion, Abierta(), (marco, caja) =>
    {
        marco.Navigate(new Page());
        AplicacionDePrueba.Esperar();
        caja.Reloj.Ahora = caja.Reloj.Ahora.AddDays(1);

        Reactivar(Window.GetWindow(marco));

        caja.Servicio.Lecturas.ShouldBe(1);
    });

    [Fact]
    public void LosLectoresDePantalla_NoOyenDatosInternos() => Abrir(aplicacion, Abierta(), (marco, _) =>
        LectorDePantalla.Leer(Window.GetWindow(marco), "Marco").ShouldAllBe(e => !e.Nombre.Contains('{') && !e.Nombre.Contains("Ledger.")));

    // Lanza el aviso de WPF: la prueba no depende de qué ventana está al frente.
    private static void Reactivar(Window ventana)
    {
        typeof(Window).GetMethod("OnActivated", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(ventana, [EventArgs.Empty]);
        AplicacionDePrueba.Esperar();
    }

    // El texto que contiene esa cifra puede ocupar varios renglones, pero se lee entero.
    private static void SeVeTodo(FrameworkElement marco, string parte) => SeLeeEntero(
        marco, Descendientes<TextBlock>(marco).Where(t => t.IsVisible && t.Text.Contains(parte)).ShouldHaveSingleItem());

    private static void CabeEntero(TextBox campo, string texto)
    {
        campo.Text.ShouldBe(texto);
        var zona = Descendientes<ScrollViewer>(campo).First();
        zona.ExtentWidth.ShouldBeLessThanOrEqualTo(zona.ViewportWidth);
    }

    private static void CabeSinDeslizar(FrameworkElement marco) =>
        Descendientes<ScrollViewer>(marco)
            .Where(s => s.IsVisible && AutomationProperties.GetName(s).Length > 0)
            .ShouldAllBe(s => s.ScrollableHeight == 0);
}
