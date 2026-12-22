using Ledger.Application.Configuracion;
using Ledger.Desktop.Ajustes;
using Ledger.Desktop.Tests.Dobles;

namespace Ledger.Desktop.Tests.Ajustes;

public sealed class ListasViewModelTests
{
    private readonly ListasFalsas _servicio = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly ListasViewModel _vm;

    public ListasViewModelTests() => _vm = new ListasViewModel(_servicio, _dialogos);

    [Fact]
    public async Task Cargar_MuestraCuantasVecesSeUso()
    {
        await _vm.CargarAsync();

        _vm.Elementos.Select(e => e.Usos).ShouldBe(["Usado en 5 pagos", "Sin usar todavía"]);
        _vm.Elementos[1].SePuedeBorrar.ShouldBeTrue();
    }

    [Fact]
    public void CambiarDeLista_CargaLaOtra()
    {
        _vm.EsCanales = true;

        _servicio.UltimoTipo.ShouldBe(TipoDeLista.CanalesDeVenta);
        _vm.Elementos.ShouldAllBe(e => e.EsCanal);
    }

    [Fact]
    public async Task Agregar_ConError_LoMuestraYConservaElNombre()
    {
        _vm.NombreNuevo = "Efectivo";

        await _vm.AgregarCommand.ExecuteAsync(null);

        _vm.Aviso.Mensaje.ShouldBe("Ya existe \"Efectivo\".");
        _vm.NombreNuevo.ShouldBe("Efectivo");
    }

    [Fact]
    public async Task Agregar_BienLimpiaElCampo()
    {
        _vm.NombreNuevo = "Nequi";

        await _vm.AgregarCommand.ExecuteAsync(null);

        _servicio.Creados.ShouldBe(["Nequi"]);
        _vm.NombreNuevo.ShouldBeEmpty();
    }

    [Fact]
    public async Task CambiarActivo_ConError_VuelveALeerLaListaParaDejarElInterruptorComoEstaba()
    {
        await _vm.CargarAsync();
        int lecturas = _servicio.Lecturas;
        _servicio.ErrorAlCambiarActivo = "No se puede desactivar el último método de pago.";

        await _vm.CambiarActivoCommand.ExecuteAsync(_vm.Elementos[0]);

        _vm.Aviso.Mensaje.ShouldBe(_servicio.ErrorAlCambiarActivo);
        _servicio.Lecturas.ShouldBe(lecturas + 1);
    }

    [Fact]
    public async Task Cargar_AlVolverALaSeccion_QuitaElAvisoAnterior()
    {
        _vm.NombreNuevo = "Efectivo";
        await _vm.AgregarCommand.ExecuteAsync(null);
        _vm.Aviso.EstaVisible.ShouldBeTrue();

        await _vm.CargarAsync();

        _vm.Aviso.EstaVisible.ShouldBeFalse();
    }
}
