using System.Globalization;
using Ledger.Desktop.Common;
using Ledger.Desktop.Inventario;
using Ledger.Desktop.Productos;
using Ledger.Domain.Inventario;

namespace Ledger.Desktop.Tests.Inventario;

public sealed class KardexViewModelTests
{
    private readonly KardexDePrueba _kardex = new();

    private KardexViewModel ViewModel => _kardex.ViewModel;

    [Fact]
    public async Task Cargar_MuestraElProductoYLosUltimosTresMeses()
    {
        await ViewModel.CargarAsync();

        ViewModel.Titulo.ShouldBe("Movimientos de Jean clásico azul");
        ViewModel.Detalle.ShouldBe("Código JE-001, Jeans");
        ViewModel.Producto!.StockActual.ShouldBe(26);
        ViewModel.Movimientos.Count.ShouldBe(7);
        _kardex.Inventario.Consultas.ShouldBe([(new DateOnly(2026, 9, 22), new DateOnly(2026, 12, 31))]);
    }

    [Theory]
    [InlineData(null, "Jeans", true, "Jeans")]
    [InlineData("JE-001", null, true, "Código JE-001, Sin categoría")]
    [InlineData("JE-001", "Jeans", false, "Código JE-001, Jeans, inactivo")]
    public async Task Detalle_NoDejaHuecos(string? codigo, string? categoria, bool activo, string esperado)
    {
        _kardex.Inventario.Producto = _kardex.Inventario.Producto with { Codigo = codigo, Categoria = categoria, Activo = activo };

        await ViewModel.CargarAsync();

        ViewModel.Detalle.ShouldBe(esperado);
    }

    [Fact]
    public async Task Cargar_ProductoQueYaNoExiste_AvisaYVuelveAProductos()
    {
        _kardex.Inventario.Existe = false;

        await ViewModel.CargarAsync();

        _kardex.Dialogos.UltimoAviso.ShouldBe("Ese producto ya no existe. La lista se va a actualizar.");
        _kardex.Navegador.Pagina.ShouldBe(typeof(ProductosPage));
    }

    [Fact]
    public void Volver_LlevaAProductos()
    {
        ViewModel.VolverCommand.Execute(null);

        _kardex.Navegador.Pagina.ShouldBe(typeof(ProductosPage));
    }

    // Loaded puede repetirse: la segunda vez el cursor no debe saltar de donde esté.
    [Fact]
    public async Task VieneAAjustar_SoloLaPrimeraVez()
    {
        var paraAjustar = new KardexDePrueba(ajustar: true).ViewModel;

        await paraAjustar.CargarAsync();
        paraAjustar.VieneAAjustar.ShouldBeTrue();
        await paraAjustar.CargarAsync();
        paraAjustar.VieneAAjustar.ShouldBeFalse();
        paraAjustar.Movimientos.Count.ShouldBe(7);

        await ViewModel.CargarAsync();
        ViewModel.VieneAAjustar.ShouldBeFalse();
    }

    [Fact]
    public async Task Periodo_AlCambiar_ConsultaOtraVezYSinMovimientosLoDice()
    {
        await ViewModel.CargarAsync();
        ViewModel.SinMovimientos.ShouldBeFalse();

        ViewModel.Fechas.Seleccionado = Periodos.Opciones.Single(o => o.Periodo == Periodo.Todo);
        _kardex.Inventario.Consultas[^1].ShouldBe((null, null));

        ViewModel.Fechas.ElegirRango(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 10));
        ViewModel.Fechas.Hasta = new DateTime(2026, 11, 12, 15, 30, 0);

        _kardex.Inventario.Consultas[^1].ShouldBe((new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 12)));
        ViewModel.Movimientos.ShouldBeEmpty();
        ViewModel.SinMovimientos.ShouldBeTrue();
        ViewModel.VerGrafico.ShouldBeFalse();
    }

    [Fact]
    public async Task DosPeriodosSeguidos_QuedaElUltimoAunqueElPrimeroTermineDespues()
    {
        await ViewModel.CargarAsync();
        var demora = new TaskCompletionSource();
        _kardex.Inventario.AlConsultar = () => demora.Task;
        ViewModel.Fechas.Seleccionado = Periodos.Opciones.Single(o => o.Periodo == Periodo.Hoy);

        _kardex.Inventario.AlConsultar = () => Task.CompletedTask;
        ViewModel.Fechas.Seleccionado = Periodos.Opciones.Single(o => o.Periodo == Periodo.Todo);
        demora.SetResult();

        ViewModel.Movimientos.Count.ShouldBe(7);
    }

    [Fact]
    public async Task Dias_ElMasRecienteDiceQuedanYLosDemasQuedaban()
    {
        await ViewModel.CargarAsync();

        ViewModel.Movimientos.Select(m => m.Dia.Titulo).Distinct().ShouldBe(
        [
            "Hoy, martes 22", "Ayer, lunes 21", "Sábado 19 de diciembre", "Martes 15 de diciembre",
            "Sábado 28 de noviembre", "Viernes 20 de noviembre",
        ]);
        ViewModel.Movimientos.Take(3).Select(m => (m.Rotulo, m.Unidades)).ShouldBe([("Quedan", "26"), ("Quedaban", "28"), ("Quedaban", "8")]);
    }

    // El último de un periodo que ya pasó no dice lo que hay hoy.
    [Fact]
    public async Task PeriodoPasado_TodosDicenQuedaban()
    {
        await ViewModel.CargarAsync();

        ViewModel.Fechas.Seleccionado = Periodos.Opciones.Single(o => o.Periodo == Periodo.MesAnterior);

        ViewModel.Movimientos.Count.ShouldBe(2);
        ViewModel.Movimientos.ShouldAllBe(m => m.Rotulo == "Quedaban");
    }

    [Fact]
    public async Task Grafico_EmpiezaConElStockInicialYLlegaHastaAhora()
    {
        await ViewModel.CargarAsync();

        ViewModel.VerGrafico.ShouldBeTrue();
        ViewModel.Existencias!.Puntos.Select(p => p.Unidades).ShouldBe([15, 9, 8, 9, 8, 28, 26]);
        ViewModel.Existencias.Desde.ShouldBe(new DateTime(2026, 11, 20, 8, 0, 0));
        ViewModel.Existencias.Hasta.ShouldBe(KardexDePrueba.Ahora);
    }

    [Fact]
    public async Task Grafico_DeUnPeriodoPasado_VaDePuntaAPuntaConLoQueHabiaAntes()
    {
        await ViewModel.CargarAsync();

        ViewModel.Fechas.ElegirRango(new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 1));
        ViewModel.Fechas.Desde = new DateTime(2026, 12, 19);

        ViewModel.Existencias!.Puntos.ShouldBe(
        [
            new(new DateTime(2026, 12, 1), 9),
            new(new DateTime(2026, 12, 15, 9, 20, 0), 8),
            new(new DateTime(2026, 12, 19, 11, 0, 0), 9),
            new(new DateTime(2026, 12, 19, 16, 40, 0), 8),
        ]);
        DateOnly.FromDateTime(ViewModel.Existencias.Hasta).ShouldBe(new DateOnly(2026, 12, 19));
    }

    // Creado con cero unidades: lo primero que tiene es una compra, y antes de ella había cero.
    [Theory]
    [InlineData(Periodo.UltimosTresMeses, "2026-09-22 00:00")]
    [InlineData(Periodo.Todo, "2026-12-21 09:00")]
    public async Task Grafico_SiLoPrimeroEsUnaCompra_SubeDesdeCero(Periodo periodo, string desde)
    {
        _kardex.Inventario.Movimientos.Clear();
        _kardex.Inventario.Movimientos.Add(InventarioFalso.De(
            TipoMovimiento.EntradaCompra, 20, 20, new DateTime(2026, 12, 21, 9, 0, 0), anterior: null, compra: 1));
        await ViewModel.CargarAsync();

        ViewModel.Fechas.Seleccionado = Periodos.Opciones.Single(o => o.Periodo == periodo);

        ViewModel.Existencias!.Puntos.Select(p => p.Unidades).ShouldBe([0, 20]);
        ViewModel.Existencias.Desde.ShouldBe(DateTime.Parse(desde, CultureInfo.InvariantCulture));
        ViewModel.VerGrafico.ShouldBeTrue();
    }

    [Fact]
    public async Task Grafico_ConSoloElStockInicial_NoSeMuestra()
    {
        _kardex.Inventario.Movimientos.RemoveRange(0, 6);

        await ViewModel.CargarAsync();

        ViewModel.Movimientos.ShouldHaveSingleItem().Movimiento.Tipo.ShouldBe(TipoMovimiento.StockInicial);
        ViewModel.VerGrafico.ShouldBeFalse();
    }

    [Fact]
    public async Task Ajustar_ApareceDePrimeroYLaTarjetaCambia()
    {
        await ViewModel.CargarAsync();

        await AjustarAsync(entra: false, "4", "Conteo físico");

        ViewModel.Producto!.StockActual.ShouldBe(22);
        ViewModel.Movimientos[0].Titulo.ShouldBe("Ajuste: conteo físico");
        ViewModel.Ajuste.Aviso.Mensaje.ShouldBe("Ajuste registrado.");
    }

    [Fact]
    public async Task Ajustar_ConOtroPeriodo_ActualizaElStockDeLaTarjeta()
    {
        await ViewModel.CargarAsync();
        ViewModel.Fechas.Seleccionado = Periodos.Opciones.Single(o => o.Periodo == Periodo.MesAnterior);

        await AjustarAsync(entra: true, "4", "Conteo físico");

        ViewModel.Producto!.StockActual.ShouldBe(30);
        ViewModel.Movimientos.Count.ShouldBe(2);
    }

    private Task AjustarAsync(bool entra, string cantidad, string motivo)
    {
        ViewModel.Ajuste.EsEntrada = entra;
        ViewModel.Ajuste.Cantidad = cantidad;
        ViewModel.Ajuste.Motivo = motivo;
        return ViewModel.Ajuste.RegistrarCommand.ExecuteAsync(null);
    }
}
