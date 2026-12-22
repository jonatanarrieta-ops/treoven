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

    // En un método la marca dice que va al cajón, no que sea virtual.
    [Fact]
    public async Task LaMarca_SoloSeMuestraComoVirtualEnLosCanales()
    {
        await _vm.CargarAsync();
        _vm.Elementos.ShouldAllBe(e => !e.EsVirtual);

        _vm.EsCanales = true;

        _vm.Elementos.Select(e => e.EsVirtual).ShouldBe([true, false]);
        await _vm.CambiarVirtualCommand.ExecuteAsync(_vm.Elementos[0]);
        _servicio.MarcasCambiadas.ShouldBe([(TipoDeLista.CanalesDeVenta, _vm.Elementos[0].Id, false)]);
    }

    // La casilla sigue marcada al cambiar de lista, aunque ya no se vea.
    [Fact]
    public async Task Agregar_UnMetodoConEsVirtualMarcado_NoLoMarcaComoEfectivo()
    {
        _vm.EsCanales = true;
        _vm.NuevoEsVirtual = true;
        _vm.NombreNuevo = "TikTok";
        await _vm.AgregarCommand.ExecuteAsync(null);

        _vm.NuevoEsVirtual = true;
        _vm.EsMetodos = true;
        _vm.NombreNuevo = "Bre-B";
        await _vm.AgregarCommand.ExecuteAsync(null);

        _servicio.MarcasAlCrear.ShouldBe([true, false]);
    }
}
