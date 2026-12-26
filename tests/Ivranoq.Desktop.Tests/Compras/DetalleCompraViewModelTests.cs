using Ivranoq.Desktop.Compras;
using Wpf.Ui.Controls;

namespace Ivranoq.Desktop.Tests.Compras;

public sealed class DetalleCompraViewModelTests
{
    private readonly ComprasDePrueba _tienda = new ComprasDePrueba().ConLasDeLaPlantilla();
    private int _cambios;

    public DetalleCompraViewModelTests() => _tienda.Detalle.Cambio += (_, _) => _cambios++;

    private DetalleCompraViewModel Detalle => _tienda.Detalle;

    [Fact]
    public async Task CostoConCargos_DiceEnCuantoSaleCadaUnaYSumaExacto()
    {
        await Detalle.CargarAsync(_tienda.Numero(12).Id);

        Detalle.Momento.ShouldBe("Lunes 21 de diciembre, compra N° 12");
        Detalle.Lineas.ShouldBe(
        [
            new(_tienda.Numero(12).Lineas[0], "Con los cargos, cada una sale en $ 53.629", "miniaturas/jean.jpg", "detalle/jean.jpg"),
            new(_tienda.Numero(12).Lineas[1], "Con los cargos, cada una sale en $ 42.285", null, null),
        ]);
        Detalle.HayCargos.ShouldBeTrue();
        Detalle.Unidades.ShouldBe("32 unidades");
        (Detalle.Compra!.Subtotal, Detalle.Compra.CargosAdicionales, Detalle.Compra.Total).ShouldBe((1_532_000m, 48_000m, 1_580_000m));
        Detalle.PuedeAnularse.ShouldBeTrue();
    }

    [Fact]
    public async Task SinCargos_NoLosMenciona()
    {
        await Detalle.CargarAsync(_tienda.Numero(11).Id);

        Detalle.Lineas.Select(l => l.CostoConCargos).ShouldBe([null, null]);
        Detalle.HayCargos.ShouldBeFalse();
    }

    [Fact]
    public async Task Anulada_DiceCuandoYPorQue_YNoSePuedeAnularOtraVez()
    {
        await Detalle.CargarAsync(_tienda.Numero(8).Id);

        Detalle.PuedeAnularse.ShouldBeFalse();
        Detalle.Anulacion.ShouldBe("Anulada · 6 nov., 9:05 a.\u00a0m.");
        Detalle.MotivoDeAnulacion.ShouldBe("Se registró dos veces. Las unidades salieron del inventario.");

        await Detalle.AnularCommand.ExecuteAsync(null);
        _tienda.Dialogos.Preguntas.ShouldBe(0);
    }

    [Theory]
    [InlineData("¿Se repitió?", "¿Se repitió? Las unidades salieron del inventario.")]
    [InlineData("Repetida (era la 7)", "Repetida (era la 7). Las unidades salieron del inventario.")]
    [InlineData("Llegó incompleta.", "Llegó incompleta. Las unidades salieron del inventario.")]
    public async Task Motivo_NoRepiteElPuntoFinal(string motivo, string esperado)
    {
        _tienda.Servicio.Guardadas[4] = _tienda.Numero(8) with { MotivoAnulacion = motivo };

        await Detalle.CargarAsync(_tienda.Numero(8).Id);

        Detalle.MotivoDeAnulacion.ShouldBe(esperado);
    }

    [Fact]
    public async Task Anular_ConUnSoloCuadro_PideElMotivoYAnula()
    {
        await Detalle.CargarAsync(_tienda.Numero(12).Id);
        _tienda.Dialogos.TextoEscrito = "Se registró dos veces";

        await Detalle.AnularCommand.ExecuteAsync(null);

        _tienda.Dialogos.Preguntas.ShouldBe(1);
        _tienda.Dialogos.UltimoMensaje!.ShouldContain("compra N° 12");
        _tienda.Servicio.Anuladas.ShouldBe([(_tienda.Numero(12).Id, "Se registró dos veces")]);
        Detalle.Aviso.Mensaje.ShouldBe("Compra N° 12 anulada. Las unidades salieron del inventario.");
        Detalle.Aviso.Severidad.ShouldBe(InfoBarSeverity.Success);
        Detalle.Compra!.Anulada.ShouldBeTrue();
        Detalle.Anulacion.ShouldBe("Anulada · Hoy, 10:20 a.\u00a0m.");
        _cambios.ShouldBe(1);
    }

    [Fact]
    public async Task Anular_SiSeCancela_NoHaceNada()
    {
        await Detalle.CargarAsync(_tienda.Numero(12).Id);
        _tienda.Dialogos.TextoEscrito = null;

        await Detalle.AnularCommand.ExecuteAsync(null);

        _tienda.Dialogos.Preguntas.ShouldBe(1);
        _tienda.Servicio.Anuladas.ShouldBeEmpty();
        Detalle.Aviso.EstaVisible.ShouldBeFalse();
        _cambios.ShouldBe(0);
    }

    [Theory]
    [InlineData("  ", null, "Escriba el motivo de la anulación.")]
    [InlineData("Error", "No se puede anular: de \"Bermuda drill\" entraron 12 y solo quedan 9.", "No se puede anular: de \"Bermuda drill\" entraron 12 y solo quedan 9.")]
    public async Task Anular_SiNoSePuede_LoAvisa(string motivo, string? error, string aviso)
    {
        await Detalle.CargarAsync(_tienda.Numero(12).Id);
        _tienda.Dialogos.TextoEscrito = motivo;
        _tienda.Servicio.Error = error;

        await Detalle.AnularCommand.ExecuteAsync(null);

        Detalle.Aviso.EstaVisible.ShouldBeTrue();
        Detalle.Aviso.Mensaje.ShouldBe(aviso);
        Detalle.Aviso.Severidad.ShouldBe(InfoBarSeverity.Error);
        Detalle.PuedeAnularse.ShouldBeTrue();
        _cambios.ShouldBe(0);
    }

    [Fact]
    public async Task ElegirOtra_QuitaElAviso_YQuedarseSinNingunaNo()
    {
        await Detalle.CargarAsync(_tienda.Numero(12).Id);
        Detalle.Aviso.MostrarError("No se puede anular.");

        await Detalle.CargarAsync(null);
        Detalle.HayCompra.ShouldBeFalse();
        Detalle.Lineas.ShouldBeEmpty();
        Detalle.Aviso.EstaVisible.ShouldBeTrue();

        await Detalle.CargarAsync(_tienda.Numero(11).Id);
        Detalle.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task DosLecturasCruzadas_QuedaLaUltimaQueSePidio()
    {
        var demora = _tienda.Servicio.RetenerDetalle(_tienda.Numero(12));
        var primera = Detalle.CargarAsync(_tienda.Numero(12).Id);
        await Detalle.CargarAsync(_tienda.Numero(11).Id);

        demora.SetResult();
        await primera;

        Detalle.Compra!.Numero.ShouldBe(11);
        Detalle.Lineas.Select(l => l.Linea.Producto).ShouldBe(["Sandalia cuero", "Zapato casual"]);
    }

    [Fact]
    public async Task SiLaLecturaFalla_SePuedeVolverAPedir()
    {
        var demora = _tienda.Servicio.RetenerDetalle(_tienda.Numero(12));
        var lectura = Detalle.CargarAsync(_tienda.Numero(12).Id);
        Detalle.CompraPedida.ShouldBe(_tienda.Numero(12).Id);

        demora.SetException(new InvalidOperationException("Sin disco"));

        await Should.ThrowAsync<InvalidOperationException>(() => lectura);
        Detalle.CompraPedida.ShouldBeNull();
    }

    // Si quedara la de antes, "Anular compra" actuaría sobre una que no es la marcada en la lista.
    [Theory]
    [InlineData(11, null)]
    [InlineData(12, 12)]
    public async Task SiLaLecturaFalla_SoloSigueALaVistaLaMismaCompra(int pedida, int? aLaVista)
    {
        await Detalle.CargarAsync(_tienda.Numero(12).Id);
        _tienda.Servicio.RetenerDetalle(_tienda.Numero(pedida)).SetException(new InvalidOperationException("Sin disco"));

        await Should.ThrowAsync<InvalidOperationException>(() => Detalle.CargarAsync(_tienda.Numero(pedida).Id));

        (Detalle.Compra?.Numero).ShouldBe(aLaVista);
        Detalle.PuedeAnularse.ShouldBe(aLaVista is not null);
        Detalle.Lineas.Any().ShouldBe(aLaVista is not null);
    }

    [Fact]
    public async Task SiFallaLaRelecturaYLaCompraSaleDeLaLista_ElPanelSeVacia()
    {
        var vm = _tienda.ViewModel;
        await vm.CargarAsync();
        _tienda.Elegir(12);
        _tienda.Servicio.RetenerDetalle(_tienda.Numero(12)).SetException(new InvalidOperationException("Sin disco"));
        await Should.ThrowAsync<InvalidOperationException>(() => Detalle.CargarAsync(_tienda.Numero(12).Id));

        _tienda.Servicio.Guardadas.Remove(_tienda.Numero(12));
        await vm.CargarAsync();

        vm.CompraSeleccionada.ShouldBeNull();
        Detalle.HayCompra.ShouldBeFalse();
    }
}
