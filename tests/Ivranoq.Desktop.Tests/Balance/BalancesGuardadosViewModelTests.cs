using System.Globalization;
using Ivranoq.Application.Balance;
using Ivranoq.Desktop.Balance;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Domain.Common;

namespace Ivranoq.Desktop.Tests.Balance;

public sealed class BalancesGuardadosViewModelTests
{
    private readonly BalanceFalso _servicio = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly BalancesGuardadosViewModel _vm;

    public BalancesGuardadosViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _servicio.Guardados.AddRange(
        [
            BalanceFalso.Resumen(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 636_000m),
            BalanceFalso.Resumen(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31), -120_000m),
            BalanceFalso.Resumen(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30)),
        ]);
        _vm = new BalancesGuardadosViewModel(_servicio, _dialogos);
    }

    [Fact]
    public async Task Cargar_DiceCuantosHayYDeCuandoEsCadaUno()
    {
        await _vm.CargarAsync();

        (_vm.Titulo, _vm.SinGuardados).ShouldBe(("Guardados (3)", false));
        var fila = _vm.Filas[1];
        (fila.Periodo, fila.Cuando, fila.Monto).ShouldBe(("1 al 31 de octubre de 2026", "Guardado el 14/12/2026", "−$ 120.000"));
        fila.LecturaDeVer.ShouldBe("Ver el balance del 1 al 31 de octubre de 2026, ganancia cuando lo guardó: −$ 120.000");
        fila.LecturaDeEliminar.ShouldBe("Eliminar el balance guardado del 1 al 31 de octubre de 2026");
    }

    [Fact]
    public async Task SinNinguno_LoDice()
    {
        _servicio.Guardados.Clear();

        await _vm.CargarAsync();

        (_vm.Titulo, _vm.SinGuardados).ShouldBe(("Guardados (0)", true));
    }

    // La lista se cierra antes de preguntar: es una ventana propia y quedaría encima de la pregunta.
    [Fact]
    public async Task Eliminar_CierraLaListaPreguntaYQuitaSoloEse()
    {
        await _vm.CargarAsync();
        _vm.AbrirCommand.Execute(null);
        _vm.EstaAbierta.ShouldBeTrue();
        bool abiertaAlPreguntar = true;
        _dialogos.AlPreguntar = () => abiertaAlPreguntar = _vm.EstaAbierta;
        Resultado? avisado = null;
        _vm.EliminacionTerminada += (_, resultado) => avisado = resultado;
        var octubre = _vm.Filas[1];

        await _vm.EliminarCommand.ExecuteAsync(octubre);

        abiertaAlPreguntar.ShouldBeFalse();
        _dialogos.UltimoMensaje.ShouldBe(
            "¿Eliminar la copia del balance del 1 al 31 de octubre de 2026? Las ventas y gastos no se tocan.");
        _servicio.Eliminado.ShouldBe(octubre.Balance.Id);
        _vm.Titulo.ShouldBe("Guardados (2)");
        _vm.Filas.ShouldNotContain(octubre);
        avisado!.EsExitoso.ShouldBeTrue();
    }

    [Fact]
    public async Task Eliminar_SiDiceQueNo_NoEliminaNada()
    {
        await _vm.CargarAsync();
        _dialogos.Confirmar = false;

        await _vm.EliminarCommand.ExecuteAsync(_vm.Filas[0]);

        _dialogos.Preguntas.ShouldBe(1);
        _servicio.Eliminado.ShouldBeNull();
        _vm.Titulo.ShouldBe("Guardados (3)");
    }

    [Fact]
    public async Task Ver_CierraLaListaYDiceCualSeEligio()
    {
        await _vm.CargarAsync();
        _vm.AbrirCommand.Execute(null);
        BalanceResumen? elegido = null;
        _vm.Elegido += (_, balance) => elegido = balance;

        _vm.VerCommand.Execute(_vm.Filas[2]);

        elegido.ShouldBe(_servicio.Guardados[2]);
        _vm.EstaAbierta.ShouldBeFalse();
    }

    [Fact]
    public async Task Contiene_BuscaElMismoRango()
    {
        await _vm.CargarAsync();

        _vm.Contiene(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)).ShouldBeTrue();
        _vm.Contiene(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 29)).ShouldBeFalse();
    }
}
