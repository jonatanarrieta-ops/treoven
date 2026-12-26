using Treoven.Application.Configuracion;
using Treoven.Desktop.Ajustes;
using Treoven.Desktop.Tests.Dobles;

namespace Treoven.Desktop.Tests.Ajustes;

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
        _vm.Elementos.ShouldAllBe(e => e.TextoDeMarca == "Es virtual");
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
    public async Task Metodos_MuestranVaAlCajon()
    {
        await _vm.CargarAsync();

        (_vm.LlevaMarca, _vm.TextoDeMarca).ShouldBe((true, "Va al cajón"));
        _vm.Elementos.Select(e => (e.TextoDeMarca, e.Marcado)).ShouldBe([("Va al cajón", true), ("Va al cajón", false)]);
        _vm.Elementos[0].LecturaDeMarca.ShouldBe("Va al cajón: Efectivo");
    }

    [Fact]
    public void Canales_SiguenMostrandoVirtual()
    {
        _vm.EsCanales = true;

        (_vm.LlevaMarca, _vm.TextoDeMarca).ShouldBe((true, "Es virtual"));
        _vm.Elementos.Select(e => (e.TextoDeMarca, e.Marcado)).ShouldBe([("Es virtual", true), ("Es virtual", false)]);
    }

    // La marca de virtual no entra en ninguna cuenta.
    [Fact]
    public void Canales_NoPrometenQueSerVirtualCambieElBalance()
    {
        _vm.EsCanales = true;

        _vm.Explicacion.ShouldBe(
            "Por dónde llegan las ventas. El Balance muestra cada canal por separado; «Es virtual» es solo una nota para usted.");
    }

    [Fact]
    public void Categorias_NoMuestranMarca()
    {
        _vm.EsCategorias = true;

        _vm.LlevaMarca.ShouldBeFalse();
        _vm.Elementos.ShouldNotBeEmpty();
        _vm.Elementos.ShouldAllBe(e => !e.LlevaMarca);
    }

    [Fact]
    public async Task CambiarMarca_DeUnMetodo_LaGuarda()
    {
        await _vm.CargarAsync();

        await _vm.CambiarMarcaCommand.ExecuteAsync(_vm.Elementos[0]);
        await _vm.CambiarMarcaCommand.ExecuteAsync(_vm.Elementos[1]);

        _servicio.MarcasCambiadas.ShouldBe(
        [
            (TipoDeLista.MetodosDePago, _vm.Elementos[0].Id, false),
            (TipoDeLista.MetodosDePago, _vm.Elementos[1].Id, true),
        ]);
    }

    [Fact]
    public async Task CambiarMarca_DeUnCanal_LaGuarda()
    {
        _vm.EsCanales = true;

        await _vm.CambiarMarcaCommand.ExecuteAsync(_vm.Elementos[0]);

        _servicio.MarcasCambiadas.ShouldBe([(TipoDeLista.CanalesDeVenta, _vm.Elementos[0].Id, false)]);
    }

    [Fact]
    public async Task Subir_SubeElElemento()
    {
        await _vm.CargarAsync();

        await _vm.SubirCommand.ExecuteAsync(_vm.Elementos[1]);

        _servicio.Subidos.ShouldBe([(TipoDeLista.MetodosDePago, _vm.Elementos[1].Id)]);
        _servicio.Bajados.ShouldBeEmpty();
    }

    [Fact]
    public async Task Bajar_BajaElElemento()
    {
        await _vm.CargarAsync();

        await _vm.BajarCommand.ExecuteAsync(_vm.Elementos[0]);

        _servicio.Bajados.ShouldBe([(TipoDeLista.MetodosDePago, _vm.Elementos[0].Id)]);
        _servicio.Subidos.ShouldBeEmpty();
    }

    [Fact]
    public void Explicacion_DeMetodos_DiceDesdeCuandoVale() => _vm.Explicacion.ShouldBe(
        "Las formas en que le pagan. Marque las que van al cajón: el cambio vale para lo que cobre desde ahora.");

    [Fact]
    public async Task Agregar_ConLaMarca_LaEnviaYLaQuita()
    {
        _vm.NuevoMarcado = true;
        _vm.NombreNuevo = "Datáfono";

        await _vm.AgregarCommand.ExecuteAsync(null);

        _servicio.MarcasAlCrear.ShouldBe([true]);
        _vm.NuevoMarcado.ShouldBeFalse();
    }

    [Theory]
    [InlineData(TipoDeLista.CanalesDeVenta, TipoDeLista.MetodosDePago)]
    [InlineData(TipoDeLista.MetodosDePago, TipoDeLista.CanalesDeVenta)]
    [InlineData(TipoDeLista.MetodosDePago, TipoDeLista.Categorias)]
    public async Task CambiarDeLista_QuitaLaMarcaElegida(TipoDeLista desde, TipoDeLista hasta)
    {
        _vm.Tipo = desde;
        _vm.NuevoMarcado = true;

        _vm.Tipo = hasta;

        _vm.NuevoMarcado.ShouldBeFalse();
        _vm.NombreNuevo = "Otro";
        await _vm.AgregarCommand.ExecuteAsync(null);
        _servicio.MarcasAlCrear.ShouldBe([false]);
    }
}
