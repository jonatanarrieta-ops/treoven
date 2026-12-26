using System.Globalization;
using Ivranoq.Application.Gastos;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Gastos;
using static Ivranoq.Desktop.Tests.Gastos.GastosFalsos;

namespace Ivranoq.Desktop.Tests.Gastos;

public sealed class GastosViewModelTests
{
    private readonly GastosDePrueba _gastos = new();
    private readonly GastosFalsos _servicio;
    private readonly GastosViewModel _vm;

    public GastosViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        (_servicio, _vm) = (_gastos.Servicio, _gastos.ViewModel);
    }

    [Fact]
    public async Task Cargar_MuestraEsteMesEnDosListasConSusTotales()
    {
        await _vm.CargarAsync();

        _servicio.Filtros[0].ShouldBe(new FiltroGastos(string.Empty, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));
        _vm.Titulo.ShouldBe("Gastos de diciembre");
        _vm.Total.ShouldBe("$ 1.065.000");
        (_vm.TotalFijos, _vm.TotalVariables).ShouldBe((980_000m, 85_000m));
        _vm.Fijos.OfType<FilaDeGasto>().Select(f => f.Gasto).ShouldBe([Internet, Arriendo]);
        _vm.Variables.Select(f => f.Gasto).ShouldBe([Publicidad, Bolsas]);
        _vm.Variables[1].Detalle.ShouldBe("7 dic., Empaques Rueda");
        _vm.Variables[0].Detalle.ShouldBe("12 dic.");
        _vm.Variables[1].Lectura.ShouldBe("Bolsas, lunes 7 de diciembre, Empaques Rueda, $ 25.000");
        _gastos.Formulario.Conceptos.ShouldContain("Internet");
    }

    [Theory]
    [InlineData(Periodo.EsteMes, "Gastos de diciembre", "Noviembre completo: $ 915.000")]
    [InlineData(Periodo.MesAnterior, "Gastos de noviembre", "Octubre: $ 880.000")]
    [InlineData(Periodo.Hoy, "Gastos de hoy", "")]
    [InlineData(Periodo.UltimosSieteDias, "Gastos de los últimos 7 días", "")]
    [InlineData(Periodo.UltimosTresMeses, "Gastos de los últimos 3 meses", "")]
    [InlineData(Periodo.EsteAnio, "Gastos de 2026", "")]
    [InlineData(Periodo.Todo, "Gastos de todas las fechas", "")]
    [InlineData(Periodo.Rango, "Gastos de las fechas elegidas", "")]
    public async Task Resumen_ComparaSoloLosMeses(Periodo periodo, string titulo, string comparacion)
    {
        await _vm.CargarAsync();

        Elegir(periodo);

        _vm.Titulo.ShouldBe(titulo);
        _vm.Comparacion.ShouldBe(comparacion);
    }

    [Fact]
    public async Task GastoNuevoAMedias_AvisaAlSalirDeLaPagina()
    {
        var pagina = _vm.ShouldBeAssignableTo<IAvisaAlSalir>()!;
        await _vm.CargarAsync();
        _gastos.Formulario.EsFijo = true;
        pagina.AdvertenciaAlSalir.ShouldBeNull();

        _gastos.Formulario.Concepto = "Bolsas";
        pagina.AdvertenciaAlSalir.ShouldBe("El gasto nuevo no se ha guardado. Si sigue, se pierde.");

        _gastos.Formulario.Concepto = string.Empty;
        pagina.AdvertenciaAlSalir.ShouldBeNull();
    }

    [Fact]
    public async Task GastoQueSeCorrige_AvisaAlSalirSoloSiCambio()
    {
        var pagina = _vm.ShouldBeAssignableTo<IAvisaAlSalir>()!;
        await _vm.CargarAsync();
        await _gastos.Formulario.CorregirAsync(Bolsas);
        pagina.AdvertenciaAlSalir.ShouldBeNull();

        _gastos.Formulario.Concepto = "Bolsas grandes";

        pagina.AdvertenciaAlSalir.ShouldBe("Los cambios de \"Bolsas\" no se han guardado. Si sigue, se pierden.");
    }

    [Fact]
    public async Task LosQueFaltan_VanAlFinalDeLosFijosYNoSuman()
    {
        await _vm.CargarAsync();

        var falta = _vm.Fijos[^1].ShouldBeOfType<FilaQueFalta>();
        falta.Fijo.ShouldBe(Agua);
        falta.Detalle.ShouldBe("Falta este mes. En noviembre: $\u00A062.000");
        falta.Lectura.ShouldBe("Registrar Agua. Falta este mes. En noviembre: $\u00A062.000");
        _vm.TotalFijos.ShouldBe(980_000m);
        _vm.CuantosFaltan.ShouldBe("Falta 1");

        Elegir(Periodo.MesAnterior);
        _vm.CuantosFaltan.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(Periodo.MesAnterior, "")]
    [InlineData(Periodo.EsteAnio, "")]
    [InlineData(Periodo.EsteMes, "arr")]
    public async Task LosQueFaltan_SoloSalenEnEsteMesYSinBuscar(Periodo periodo, string texto)
    {
        await _vm.CargarAsync();

        Elegir(periodo);
        _vm.Texto = texto;

        _vm.Fijos.ShouldNotBeEmpty();
        _vm.Fijos.OfType<FilaQueFalta>().ShouldBeEmpty();
    }

    [Fact]
    public async Task Buscar_FiltraLasDosListasYComparaLoMismo()
    {
        await _vm.CargarAsync();

        _vm.Texto = "bolsas";

        _vm.Titulo.ShouldBe("Gastos de diciembre con esa búsqueda");
        _vm.Total.ShouldBe("$ 25.000");
        _vm.Comparacion.ShouldBe("Noviembre completo: $ 20.000");
        _vm.SinFijos.ShouldBeTrue();
        _vm.SinResultados.ShouldBeFalse();
        _vm.PorQueNoHay.ShouldBe("con esa búsqueda");
    }

    [Fact]
    public async Task SinGastos_LoDiceSoloDespuesDeLeer()
    {
        _servicio.Gastos.Clear();
        _servicio.Faltan.Clear();
        _vm.SinResultados.ShouldBeFalse();

        await _vm.CargarAsync();

        _vm.SinResultados.ShouldBeTrue();
        _vm.HayGastos.ShouldBeFalse();
        _vm.Total.ShouldBe("$ 0");
        _vm.PorQueNoHay.ShouldBe("en estas fechas");
    }

    [Fact]
    public async Task BusquedasCruzadas_QuedaLaUltima()
    {
        await _vm.CargarAsync();
        _servicio.Retener = true;
        Elegir(Periodo.EsteAnio);
        Elegir(Periodo.Hoy);

        _servicio.Responder(1);
        _servicio.Responder(0);

        _vm.Titulo.ShouldBe("Gastos de hoy");
        _vm.SinResultados.ShouldBeTrue();
    }

    [Fact]
    public async Task Registrar_UnoQueFalta_LoProponeYAlGuardarDejaDeFaltar()
    {
        await _vm.CargarAsync();

        await _vm.RegistrarCommand.ExecuteAsync(_vm.Fijos[^1]);
        _gastos.Formulario.Concepto.ShouldBe("Agua");
        _servicio.Creados.ShouldBeEmpty();
        await _gastos.Formulario.GuardarCommand.ExecuteAsync(null);

        _vm.Fijos.OfType<FilaQueFalta>().ShouldBeEmpty();
        _vm.Total.ShouldBe("$ 1.127.000");
        _gastos.Formulario.Aviso.Mensaje.ShouldBe("Gasto registrado: Agua por $\u00a062.000.");
    }

    [Fact]
    public async Task Corregir_AbreEseGasto()
    {
        await _vm.CargarAsync();

        await _vm.CorregirCommand.ExecuteAsync(_vm.Variables[1]);

        _gastos.Formulario.Gasto.ShouldBe(Bolsas);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GastoQueYaNoExiste_SaleDeLaListaYDelFormulario_YElErrorSigueALaVista(bool eliminar)
    {
        await _vm.CargarAsync();
        await _vm.CorregirCommand.ExecuteAsync(_vm.Variables[1]);
        _gastos.Formulario.Valor = "27.000";
        _servicio.Gastos.Remove(Bolsas);
        _servicio.Error = ServicioDeGastos.GastoNoExiste;

        await (eliminar ? _gastos.Formulario.EliminarCommand : _gastos.Formulario.GuardarCommand).ExecuteAsync(null);

        _vm.Variables.Select(f => f.Gasto).ShouldBe([Publicidad]);
        _gastos.Formulario.Titulo.ShouldBe("Nuevo gasto");
        _gastos.Formulario.HayCambios.ShouldBeFalse();
        _gastos.Formulario.Aviso.Mensaje.ShouldBe("El gasto no existe.");

        // El segundo toque de un doble clic no lo tapa.
        await _gastos.Formulario.GuardarCommand.ExecuteAsync(null);
        _gastos.Formulario.Aviso.EstaVisible.ShouldBeTrue();
        _gastos.Formulario.Aviso.Mensaje.ShouldBe("El gasto no existe.");
    }

    [Fact]
    public async Task CambiarElPeriodo_MientrasSeCorrige_NoBorraLoEscrito()
    {
        await _vm.CargarAsync();
        await _vm.CorregirCommand.ExecuteAsync(_vm.Variables[1]);
        _gastos.Formulario.Valor = "27.000";

        Elegir(Periodo.MesAnterior);

        _gastos.Formulario.Gasto!.Id.ShouldBe(Bolsas.Id);
        _gastos.Formulario.Valor.ShouldBe("27.000");
    }

    [Fact]
    public async Task GastoQueSaleDelFiltro_LimpiaElFormulario()
    {
        await _vm.CargarAsync();
        await _vm.CorregirCommand.ExecuteAsync(_vm.Variables[1]);

        Elegir(Periodo.MesAnterior);

        _gastos.Formulario.Gasto.ShouldBeNull();
        _gastos.Formulario.Concepto.ShouldBeEmpty();
    }

    [Fact]
    public async Task CambiarElFiltro_QuitaElAvisoDeLoAnterior()
    {
        await _vm.CargarAsync();
        _gastos.Formulario.Aviso.MostrarExito("Gasto eliminado.");

        Elegir(Periodo.MesAnterior);

        _gastos.Formulario.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task VieneARegistrar_SoloSiLoPidioInicio(bool pedido)
    {
        if (pedido)
        {
            _gastos.PorRegistrar.Pedir();
        }

        await _vm.CargarAsync();
        _vm.VieneARegistrar.ShouldBe(pedido);

        await _vm.CargarAsync();
        _vm.VieneARegistrar.ShouldBeFalse();
    }

    private void Elegir(Periodo periodo) => _vm.Fechas.Seleccionado = _vm.Fechas.Opciones.Single(o => o.Periodo == periodo);
}
