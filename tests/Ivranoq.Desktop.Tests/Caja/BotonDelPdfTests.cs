using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Navigation;
using Ivranoq.Application.Caja;
using Ivranoq.Application.Configuracion;
using Ivranoq.Desktop.Caja;
using Ivranoq.Desktop.Tema;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Domain.Configuracion;
using static Ivranoq.Desktop.Tests.Caja.CajaDePrueba;
using static Ivranoq.Desktop.Tests.Caja.DiasDePrueba;
using static Ivranoq.Desktop.Tests.Caja.PantallaDeCaja;
using static Ivranoq.Desktop.Tests.Dobles.ArbolVisual;
using static Ivranoq.Desktop.Tests.Dobles.TamanoDePagina;
using static Ivranoq.Desktop.Tests.Dobles.TextosDibujados;

namespace Ivranoq.Desktop.Tests.Caja;

[Collection(nameof(AplicacionDePrueba))]
public sealed class BotonDelPdfTests(AplicacionDePrueba aplicacion)
{
    private const string Texto = "Guardar en PDF";
    private const decimal Millones = 12_500_000m;

    [Theory]
    [InlineData(AnchoChico, AltoChico)]
    [InlineData(AnchoGrande, AltoGrande)]
    public void EnLaCajaCerrada_SeUsaConElTeclado_SinPerderElFoco(double ancho, double alto) => Abrir(
        aplicacion,
        CerradaHoy(),
        (marco, caja) =>
        {
            EstanCompletos(marco, Texto, "Volver a abrir");
            caja.Dialogos.Archivo = "Caja.pdf";
            var boton = Boton(marco, Texto);
            MarcoDeFoco.EstaCompleto(boton, marco);
            boton.Focus().ShouldBeTrue();

            Presionar(Key.Enter);

            caja.Pdf.Guardados.Count.ShouldBe(1);
            boton.IsKeyboardFocused.ShouldBeTrue();
        },
        ancho,
        alto);

    [Fact]
    public void ConLaCajaAbierta_NoSeOfrece() => Abrir(aplicacion, Abierta(), (marco, _) => Botones(marco).ShouldBeEmpty());

    [Fact]
    public void DiaSinCaja_NoOfrecePdf() => ConLosDias(DeLaMaqueta, (marco, dias) =>
    {
        Botones(marco).ShouldHaveSingleItem();

        dias.Elegir(17);
        AplicacionDePrueba.Esperar();

        Botones(marco).ShouldBeEmpty();
        dias.ViewModel.GuardarEnPdfCommand.Execute(null);
        dias.Dialogos.NombresSugeridos.ShouldBeEmpty();
    });

    [Fact]
    public void DiaSinCerrar_NoOfrecePdf() => ConLosDias(
        new([Completa(21, 100_000m, 0m) with { Cerrada = null, Contado = null, Nota = null }], []),
        (marco, dias) =>
        {
            dias.ViewModel.Elegido!.Cuenta.TieneCuenta.ShouldBeTrue();
            Botones(marco).ShouldBeEmpty();
        });

    [Theory]
    [InlineData(AnchoChico, AltoChico)]
    [InlineData(AnchoGrande, AltoGrande)]
    public void EnLosDiasAnteriores_SeUsaConElTeclado_YSiFallaLoDice(double ancho, double alto) => ConLosDias(
        DeLaMaqueta,
        (marco, dias) =>
        {
            dias.Dialogos.Archivo = "Caja.pdf";
            dias.Pdf.Error = new IOException();
            var boton = Botones(marco).ShouldHaveSingleItem();
            boton.Focus().ShouldBeTrue();

            Presionar(Key.Enter);

            boton.IsKeyboardFocused.ShouldBeTrue();
            SeLeeEntero(marco, Descendientes<TextBlock>(marco).Single(t => t.IsVisible && t.Text == dias.ViewModel.Aviso.Mensaje));
            EstanCompletos(marco, Texto);
        },
        ancho,
        alto);

    [Theory]
    [InlineData(AnchoChico, 480)]
    [InlineData(AnchoChico, AltoChico)]
    public void LaCuentaLarga_NoTapaElBoton_YSuMarcoDeFocoSaleEntero(double ancho, double alto) => ConLosDias(
        new([Completa(21, Millones, -Millones, new string('n', 200)) with { CuentaCorregida = Dia(21, Millones).Cuenta }], []),
        (marco, _) =>
        {
            var panel = Descendientes<PanelDelDia>(marco).Single();
            var zona = Con<ScrollViewer>(panel, "Zona");
            zona.Focusable.ShouldBeTrue();
            var enElPanel = zona.TransformToVisual(panel).TransformBounds(new Rect(zona.RenderSize));
            var boton = Botones(marco).ShouldHaveSingleItem();

            // El control llega hasta el borde de adentro del panel: ahí el marco se ve entero.
            new Rect(panel.RenderSize).Contains(MarcoDeFoco.De(zona, panel)).ShouldBeTrue();
            enElPanel.Bottom.ShouldBeLessThan(boton.TranslatePoint(default, panel).Y);
            EstanCompletos(marco, Texto);
        },
        ancho,
        alto);

    [Fact]
    public void LasIniciales_LlevanElColorDeLaPaleta()
    {
        foreach (var paleta in Enum.GetValues<Paleta>())
        {
            var principal = Paletas.De(paleta).Principal;
            new ColorDeLaPaleta().De(paleta).ShouldBe(new ColorDeMarca(principal.R, principal.G, principal.B));
        }
    }

    private static List<Button> Botones(DependencyObject raiz) =>
        [.. Descendientes<Button>(raiz).Where(b => b.IsVisible && b.Content as string == Texto)];

    private void ConLosDias(HistorialDeCaja historial, Action<Frame, DiasDePrueba> prueba, double ancho = AnchoGrande, double alto = AltoGrande) =>
        aplicacion.Ejecutar(() =>
        {
            var dias = new DiasDePrueba(historial);
            var marco = new Frame { NavigationUIVisibility = NavigationUIVisibility.Hidden, Width = ancho, Height = alto };
            var ventana = new Window { Content = marco, Width = ancho + 40, Height = alto + 60 };
            AplicacionDePrueba.Mostrar(ventana);
            try
            {
                marco.Navigate(new DiasDeCajaPage(dias.ViewModel) { Language = XmlLanguage.GetLanguage("es-CO") });
                AplicacionDePrueba.Esperar();
                prueba(marco, dias);
            }
            finally
            {
                ventana.Close();
            }
        });
}
