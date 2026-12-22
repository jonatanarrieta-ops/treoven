using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Application.Gastos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Gastos;
using Ledger.Desktop.Tests.Dobles;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Dobles.TextosDibujados;
using static Ledger.Desktop.Tests.Gastos.GastosFalsos;
using static Ledger.Desktop.Tests.Gastos.PantallaDeGastos;

namespace Ledger.Desktop.Tests.Gastos;

// 818 x 562 y 1018 x 662: lo que le queda a la página en ventanas de 900 x 600 y de 1100 x 700.
[Collection(nameof(AplicacionDePrueba))]
public sealed class GastosPageTests(AplicacionDePrueba aplicacion)
{
    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void ConMillones_NoCortaNingunaCifra(double ancho, double alto) => ConLaPagina(
        (marco, gastos) =>
        {
            EstanCompletos(
                marco, "$ 37.500.000", "Noviembre completo: $ 12.500.000", "Fijos $ 25.000.000", "Variables $ 12.500.000",
                "$ 13.000.000", "$ 12.000.000", "$ 12.500.000", "Guardar gasto", "Nota (opcional)");

            gastos.ViewModel.RegistrarCommand.Execute(gastos.ViewModel.Fijos[^1]);
            AplicacionDePrueba.Esperar();
            var valor = Con<TextBox>(marco, "Valor");
            valor.Text.ShouldBe("12.500.123");
            Descendientes<ScrollViewer>(valor).First().ExtentWidth
                .ShouldBeLessThanOrEqualTo(Descendientes<ScrollViewer>(valor).First().ViewportWidth);
        },
        ancho,
        alto,
        gastos =>
        {
            gastos.Servicio.Gastos.Clear();
            gastos.Servicio.Gastos.AddRange(
            [
                Fijo("Arriendo del local y de la bodega del segundo piso", 1, 13_000_000m, "Inmobiliaria Centro y Asociados de Medellín"),
                Fijo("Nómina", 2, 12_000_000m),
                Variable("Publicidad", 3, 12_500_000m),
                Fijo("Arriendo", 1, 12_500_000m) with { Fecha = new DateOnly(2026, 11, 1) },
            ]);
            gastos.Servicio.Faltan[0] = Agua with { Valor = 12_500_123m };
        });

    [Theory]
    [InlineData(818, 562, true)]
    [InlineData(1018, 662, false)]
    public void LosDosPaneles_SeApilanEnLaVentanaPequena(double ancho, double alto, bool apilados) => ConLaPagina(
        (marco, _) =>
        {
            var (fijos, variables) = (Lugar(marco, "Fijos"), Lugar(marco, "Variables"));
            (variables.Y > fijos.Y).ShouldBe(apilados);
            (variables.X > fijos.X).ShouldBe(!apilados);
            EstanCompletos(marco, "Falta 1");

            // La barra de desplazamiento no tapa los valores.
            var lista = Con<ListaDeFichas>(marco, "Fijos");
            lista.ActualHeight.ShouldBeGreaterThan(100);
            var renglon = Renglon(marco, Arriendo.Id);
            Lugar(lista, renglon).X.ShouldBe(0);
            renglon.ActualWidth.ShouldBeLessThanOrEqualTo(lista.ActualWidth - 10);
        },
        ancho,
        alto);

    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void ElegirFechas_NoMueveElPeriodoNiElBuscador(double ancho, double alto) => ConLaPagina(
        (marco, gastos) =>
        {
            var periodo = Descendientes<ComboBox>(Con<SelectorDePeriodo>(marco)).Single();
            var buscador = Con<TextBox>(marco, "Buscador");
            var antes = (Lugar(marco, periodo), Lugar(marco, buscador), buscador.ActualWidth);
            buscador.ActualWidth.ShouldBe(220);

            Elegir(gastos, Periodo.Rango);

            (Lugar(marco, periodo), Lugar(marco, buscador), buscador.ActualWidth).ShouldBe(antes);
            var fechas = Descendientes<DatePicker>(Con<SelectorDePeriodo>(marco)).ToList();
            fechas.Count.ShouldBe(2);
            var titulo = Con<EncabezadoDePagina>(marco);
            fechas.ShouldAllBe(f => f.IsVisible && Lugar(marco, f).Y >= Lugar(marco, titulo).Y + titulo.ActualHeight);
            Lugar(marco, fechas[1]).X.ShouldBeLessThan(ancho - fechas[1].ActualWidth);
        },
        ancho,
        alto);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ElCursorVaAlConcepto_SoloSiSeVieneDeInicio(bool pedido) => ConLaPagina(
        (marco, _) => Con<ComboBox>(marco, "Concepto").IsKeyboardFocusWithin.ShouldBe(pedido),
        preparar: gastos =>
        {
            if (pedido)
            {
                gastos.PorRegistrar.Pedir();
            }
        });

    [Fact]
    public void Teclado_RegistraUnGastoSinRaton_YQuedaListoParaOtro() => ConLaPagina(
        (marco, gastos) =>
        {
            Escribir("Stickers");
            Presionar(Key.Tab);
            Escribir("12500");
            for (int i = 0; i < 10 && Keyboard.FocusedElement is not Button { Name: "Guardar" }; i++)
            {
                Presionar(Key.Tab);
            }

            Presionar(Key.Enter);

            var creado = gastos.Servicio.Creados.ShouldHaveSingleItem();
            (creado.Concepto, creado.Valor).ShouldBe(("Stickers", 12_500m));
            Con<ComboBox>(marco, "Concepto").IsKeyboardFocusWithin.ShouldBeTrue();
            Con<ComboBox>(marco, "Concepto").Text.ShouldBeEmpty();
            Descendientes<Wpf.Ui.Controls.InfoBar>(marco).Single().IsOpen.ShouldBeTrue();
        },
        preparar: gastos => gastos.PorRegistrar.Pedir());

    [Fact]
    public void Teclado_TabEntraUnaVezACadaLista_YLasFlechasLleganAlQueFalta() => ConLaPagina((marco, gastos) =>
    {
        Con<Button>(marco, "Guardar").Focus();
        Presionar(Key.F2);
        Con<TextBox>(marco, "Buscador").IsKeyboardFocused.ShouldBeTrue();

        Presionar(Key.Tab);
        FilaEnfocada().ShouldBe(gastos.ViewModel.Fijos[0]);
        Presionar(Key.Down);
        Presionar(Key.Down);
        FilaEnfocada().ShouldBe(gastos.ViewModel.Fijos[^1]);
        Presionar(Key.Tab);
        FilaEnfocada().ShouldBe(gastos.ViewModel.Variables[0]);
        Presionar(Key.Tab);
        Keyboard.FocusedElement.ShouldBeOfType<RadioButton>();
        Presionar(Key.Tab);
        Con<ComboBox>(marco, "Concepto").IsKeyboardFocusWithin.ShouldBeTrue();
    });

    [Fact]
    public void Registrar_LlenaElFormulario_YDejaElValorListoParaCambiarlo() => ConLaPagina((marco, gastos) =>
    {
        var boton = Descendientes<Button>(marco).Single(b => b.Content is "Registrar");
        boton.Focus();
        Presionar(Key.Enter);

        Con<ComboBox>(marco, "Concepto").Text.ShouldBe("Agua");
        Con<ComboBox>(marco, "Proveedor").Text.ShouldBe("Acueducto");
        var valor = Con<TextBox>(marco, "Valor");
        valor.IsKeyboardFocused.ShouldBeTrue();
        valor.SelectedText.ShouldBe("62.000");
        gastos.Servicio.Creados.ShouldBeEmpty();
    });

    [Fact]
    public void Corregir_MarcaElRenglonYOfreceEliminarYCancelar() => ConLaPagina((marco, gastos) =>
    {
        Con<Button>(marco, "Eliminar").IsVisible.ShouldBeFalse();
        Con<Button>(marco, "Cancelar").IsVisible.ShouldBeFalse();
        Renglon(marco, Bolsas.Id).Focus();
        Presionar(Key.Enter);

        Renglon(marco, Bolsas.Id).BorderThickness.Left.ShouldBe(6);
        Renglon(marco, Publicidad.Id).BorderThickness.Left.ShouldBe(1);
        Con<Button>(marco, "Eliminar").IsVisible.ShouldBeTrue();
        Con<Button>(marco, "Cancelar").IsVisible.ShouldBeTrue();
        EstanCompletos(marco, "Corregir gasto", "Eliminar", "Cancelar");

        Con<Button>(marco, "Eliminar").Focus();
        Presionar(Key.Enter);

        gastos.Servicio.Eliminados.ShouldBe([Bolsas.Id]);
        gastos.ViewModel.Variables.ShouldHaveSingleItem();
        Con<ComboBox>(marco, "Concepto").IsKeyboardFocusWithin.ShouldBeTrue();
    });

    // Una lista desplegable editable borra su texto cuando le cambian las opciones.
    [Fact]
    public void VolverALeerLasSugerencias_NoBorraLoQueSeEstaEscribiendo() => ConLaPagina((marco, gastos) =>
    {
        gastos.Formulario.Concepto = "Bolsas";
        gastos.Formulario.Proveedor = "Empaques Rueda";

        gastos.Servicio.Gastos.Add(Fijo("Aseo", 3, 1_000m));
        gastos.Formulario.CargarSugerenciasAsync().IsCompleted.ShouldBeTrue();
        AplicacionDePrueba.Esperar();

        Con<ComboBox>(marco, "Concepto").Items.Count.ShouldBe(5);
        Con<ComboBox>(marco, "Concepto").Text.ShouldBe("Bolsas");
        Con<ComboBox>(marco, "Proveedor").Text.ShouldBe("Empaques Rueda");
        (gastos.Formulario.Concepto, gastos.Formulario.Proveedor).ShouldBe(("Bolsas", "Empaques Rueda"));
    });

    [Fact]
    public void FechaQueNoSeEntiende_LoDiceYNoGuardaConLaDeAntes() => ConLaPagina((marco, gastos) =>
    {
        gastos.Formulario.Concepto = "Bolsas";
        gastos.Formulario.Valor = "25.000";
        var fecha = Con<DatePicker>(marco, "Fecha");
        var campo = Descendientes<TextBox>(fecha).Single();
        campo.Focus();
        campo.Text = "35/77/2026";
        Con<TextBox>(marco, "Nota").Focus();
        AplicacionDePrueba.Esperar();

        gastos.Formulario.Aviso.Mensaje.ShouldStartWith("La fecha no se entendió.");
        gastos.Formulario.GuardarCommand.Execute(null);

        gastos.Servicio.Creados.ShouldBeEmpty();
        fecha.IsKeyboardFocusWithin.ShouldBeTrue();
    });

    // Al volver de otra ventana, la siguiente tecla borraría lo que estaba a medio escribir.
    [Fact]
    public void AlVolverDeOtraVentana_LoEscritoNoQuedaSeleccionado() => ConLaPagina((marco, _) =>
    {
        var valor = Con<TextBox>(marco, "Valor");
        valor.Text = "25.0";
        valor.Focus();
        valor.CaretIndex = 4;

        AplicacionDePrueba.ConOtraVentanaEncima(valor, () => { });

        valor.SelectionLength.ShouldBe(0);
    });

    [Fact]
    public void ConMuchosGastos_SoloDibujaLosQueSeVen_YAlFiltrarVuelveArriba() => ConLaPagina(
        (marco, gastos) =>
        {
            var lista = Con<ListaDeFichas>(marco, "Variables");
            Descendientes<Button>(lista).Count().ShouldBeInRange(1, 40);
            VirtualizingPanel.GetVirtualizationMode(lista).ShouldBe(VirtualizationMode.Recycling);
            var barra = Descendientes<ScrollViewer>(lista).First();
            barra.ScrollToBottom();
            AplicacionDePrueba.Esperar();
            barra.VerticalOffset.ShouldBeGreaterThan(0);

            Elegir(gastos, Periodo.EsteAnio);

            barra.VerticalOffset.ShouldBe(0);
        },
        preparar: gastos => gastos.Servicio.Gastos.AddRange(Enumerable.Range(0, 300).Select(i => Variable($"Bolsa {i}", 3, 1_000m + i))));

    // En la misma lista hay renglones de dos clases, cada una con su orden: al deslizar no se pueden confundir.
    [Fact]
    public void FijosLargos_SeRecorrenHastaLosQueFaltanYDeVuelta() => ConLaPagina(
        (marco, gastos) =>
        {
            var lista = Con<ListaDeFichas>(marco, "Fijos");
            var barra = Descendientes<ScrollViewer>(lista).First();
            foreach (double donde in new double[] { 1, 0, 0.5, 1 })
            {
                barra.ScrollToVerticalOffset(donde * barra.ScrollableHeight);
                AplicacionDePrueba.Esperar();
            }

            var ultimo = Descendientes<Button>(lista).Single(b => b.DataContext == gastos.ViewModel.Fijos[^1]);
            ultimo.Command.ShouldBe(gastos.ViewModel.RegistrarCommand);
            Lugar(lista, ultimo).Y.ShouldBeLessThan(lista.ActualHeight);
        },
        818,
        562,
        gastos =>
        {
            gastos.Servicio.Gastos.AddRange(Enumerable.Range(0, 30).Select(i => Fijo($"Fijo {i}", 3, 1_000m)));
            gastos.Servicio.Faltan.AddRange(Enumerable.Range(0, 30).Select(i => Agua with { Concepto = $"Falta {i}" }));
        });

    // Volver a leer las sugerencias no puede llevarse el aviso.
    [Fact]
    public void CorregirUnoQueYaNoExiste_DejaElErrorALaVistaYElCursorEnElConcepto() => ConLaPagina((marco, gastos) =>
    {
        Renglon(marco, Bolsas.Id).Focus();
        Presionar(Key.Enter);
        gastos.Servicio.Gastos.Remove(Bolsas);
        gastos.Servicio.Error = ServicioDeGastos.GastoNoExiste;
        Con<Button>(marco, "Guardar").Focus();
        Presionar(Key.Enter);

        var aviso = Descendientes<Wpf.Ui.Controls.InfoBar>(marco).Single();
        (aviso.IsOpen, aviso.Message).ShouldBe((true, "El gasto no existe."));
        Con<ComboBox>(marco, "Concepto").IsKeyboardFocusWithin.ShouldBeTrue();
        Con<ComboBox>(marco, "Concepto").Text.ShouldBeEmpty();
    });

    [Fact]
    public void SinNada_LoDiceUnaSolaVez() => ConLaPagina(
        (marco, _) =>
        {
            EstanCompletos(marco, "No hay gastos en estas fechas.");
            Con<ListaDeFichas>(marco, "Fijos").IsVisible.ShouldBeFalse();
            Con<Grid>(marco, "Barra").IsVisible.ShouldBeFalse();
        },
        preparar: gastos =>
        {
            gastos.Servicio.Gastos.Clear();
            gastos.Servicio.Faltan.Clear();
        });

    [Fact]
    public void LosLectoresDePantalla_OyenCadaRenglonYLoQueFalta() => ConLaPagina((marco, _) =>
    {
        var ventana = Window.GetWindow(marco);
        var fijos = LectorDePantalla.Leer(ventana, "Fijos").Where(e => e.EsBoton).Select(e => e.Nombre).ToList();
        fijos.ShouldBe(
        [
            "Internet, sábado 5 de diciembre, $ 85.000",
            "Arriendo, martes 1 de diciembre, Inmobiliaria Centro, $ 895.000",
            "Registrar Agua. Falta este mes. En noviembre: $\u00A062.000",
        ]);

        var pagina = LectorDePantalla.Leer(ventana, "Marco").Select(e => e.Nombre).Where(n => n.Length > 0).ToList();
        string[] campos =
            ["Buscar por concepto o proveedor", "Periodo", "Concepto", "Valor", "Fecha", "Proveedor (opcional)", "Nota (opcional)"];
        campos.Except(pagina).ShouldBeEmpty();
        pagina.ShouldAllBe(n => !n.Contains('{') && !n.Contains("Ledger."));
    });

    private void ConLaPagina(
        Action<Frame, GastosDePrueba> prueba, double ancho = 1018, double alto = 662, Action<GastosDePrueba>? preparar = null) =>
        PantallaDeGastos.Abrir(aplicacion, prueba, ancho, alto, preparar);
}
