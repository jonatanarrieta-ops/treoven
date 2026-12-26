using System.Globalization;
using System.Windows.Controls;
using System.Windows.Input;
using Ivranoq.Desktop.Gastos;
using Ivranoq.Desktop.Tests.Dobles;
using static Ivranoq.Desktop.Tests.Dobles.ArbolVisual;
using static Ivranoq.Desktop.Tests.Dobles.TamanoDePagina;
using static Ivranoq.Desktop.Tests.Dobles.TextosDibujados;
using static Ivranoq.Desktop.Tests.Gastos.GastosFalsos;
using static Ivranoq.Desktop.Tests.Gastos.PantallaDeGastos;

namespace Ivranoq.Desktop.Tests.Gastos;

[Collection(nameof(AplicacionDePrueba))]
public sealed class PlataDeLaCajaEnGastosTests(AplicacionDePrueba aplicacion)
{
    [Theory]
    [InlineData(null, "Bolsas, lunes 7 de diciembre, pagado con plata de la caja, $ 25.000", "7 dic., con plata de la caja")]
    [InlineData(
        "Empaques Rueda", "Bolsas, lunes 7 de diciembre, Empaques Rueda, pagado con plata de la caja, $ 25.000",
        "7 dic., con plata de la caja, Empaques Rueda")]
    public void Fila_DeUnGastoDeCaja_LoDiceEnSuLectura(string? proveedor, string lectura, string detalle) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var fila = new FilaDeGasto(Bolsas with { DeCaja = true, Proveedor = proveedor }, new DateOnly(2026, 12, 15));

        fila.Lectura.Replace('\u00A0', ' ').ShouldBe(lectura);
        fila.Detalle.Replace('\u00A0', ' ').ShouldBe(detalle);
    });

    [Theory]
    [InlineData(AnchoChico, AltoSinDeslizar)]
    [InlineData(AnchoGrande, AltoGrande)]
    public void LaCasillaDeLaCaja_SeVeSinDeslizarNiTaparGuardar(double ancho, double alto) => Abrir(
        aplicacion,
        (marco, _) =>
        {
            CabeEntero("Se resta de lo que debe haber hoy en el cajón.");

            Renglon(marco, Bolsas.Id).Focus();
            Presionar(Key.Enter);
            Con<CheckBox>(marco, "DeCaja").IsChecked.ShouldBe(true);
            EstanCompletos(marco, "7 dic., con plata de la caja");
            CabeEntero("Cambia la cuenta del día en que lo registró, no la de hoy.");

            void CabeEntero(string pista)
            {
                EstanCompletos(marco, "Pagado con plata de la caja");
                var texto = Descendientes<TextBlock>(marco).Single(t => t.IsVisible && t.Text == pista);
                SeLeeEntero(marco, texto);
                Con<ScrollViewer>(marco, "ZonaDeDatos").ScrollableHeight.ShouldBe(0);
                var guardar = Con<Button>(marco, "Guardar");
                (Lugar(marco, texto).Y + texto.ActualHeight).ShouldBeLessThanOrEqualTo(Lugar(marco, guardar).Y);
                (Lugar(marco, guardar).Y + guardar.ActualHeight).ShouldBeLessThanOrEqualTo(alto);
            }
        },
        ancho,
        alto,
        gastos => gastos.Servicio.Gastos[1] = Bolsas with { DeCaja = true, Proveedor = null });

    [Theory]
    [InlineData(AnchoChico, AltoSinDeslizar, false)]
    [InlineData(AnchoChico, AltoSinDeslizar, true)]
    [InlineData(AnchoGrande, AltoGrande, false)]
    [InlineData(AnchoGrande, AltoGrande, true)]
    public void ElMarcoDeFocoDeLaCasilla_SeVeCompletoYNoTocaLaPista(double ancho, double alto, bool corrigiendo) => Abrir(
        aplicacion,
        (marco, gastos) =>
        {
            if (corrigiendo)
            {
                Renglon(marco, Bolsas.Id).Focus();
                Presionar(Key.Enter);
            }

            var casilla = Con<CheckBox>(marco, "DeCaja");
            var pista = Descendientes<TextBlock>(marco).Single(t => t.Text == gastos.Formulario.PistaDeCaja);

            MarcoDeFoco.EstaCompleto(casilla, marco);
            MarcoDeFoco.De(casilla, marco).Bottom.ShouldBeLessThan(Lugar(marco, pista).Y);
            MarcoDeFoco.De(casilla, marco).Top.ShouldBeGreaterThan(
                Lugar(marco, Con<DatePicker>(marco, "Fecha")).Y + Con<DatePicker>(marco, "Fecha").ActualHeight);
            Con<ScrollViewer>(marco, "ZonaDeDatos").ScrollableHeight.ShouldBe(0);
        },
        ancho,
        alto,
        preparar: null);
}
