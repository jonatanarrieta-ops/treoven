using Ledger.Application.Compras;
using Ledger.Desktop.Common;
using Ledger.Desktop.Compras;
using Ledger.Desktop.Tests.Dobles;
using static Ledger.Desktop.Tests.Compras.ComprasDePrueba;

namespace Ledger.Desktop.Tests.Compras;

public sealed class ComprasViewModelTests
{
    private readonly ComprasDePrueba _tienda = new ComprasDePrueba().ConLasDeLaPlantilla();

    private ComprasViewModel Vm => _tienda.ViewModel;

    private IEnumerable<int> Numeros => Vm.Compras.Select(f => f.Compra.Numero);

    [Fact]
    public async Task Cargar_BuscaLosUltimosTresMesesSinAnuladas_YNoEligeNinguna()
    {
        await Vm.CargarAsync();

        _tienda.Servicio.Filtros.ShouldBe([new FiltroCompras(new(2026, 9, 22), new(2026, 12, 31), string.Empty)]);
        Numeros.ShouldBe([12, 11, 10, 9]);
        Vm.CompraSeleccionada.ShouldBeNull();
        _tienda.Servicio.Detalles.ShouldBe(0);
    }

    [Fact]
    public async Task Cargar_AgrupaPorMes_YLasAnuladasNoSuman()
    {
        Vm.MostrarAnuladas = true;
        await Vm.CargarAsync();

        Vm.Compras.Select(f => f.Mes).ShouldBe(
        [
            new("Diciembre", "$ 3.260.000"), new("Diciembre", "$ 3.260.000"), new("Diciembre", "$ 3.260.000"),
            new("Noviembre", "$ 1.040.000"), new("Noviembre", "$ 1.040.000"),
        ]);
        (Vm.Comprado, Vm.Unidades, Vm.Proveedores).ShouldBe(("$ 4.300.000", "117", "3"));
    }

    [Fact]
    public async Task Mes_DeOtroAnio_LoDice_YSoloConAnuladasNoLlevaTotal()
    {
        _tienda.Servicio.Guardadas.Add(Anulada(Compra(7, new(2025, 11, 3), "Temu", 0m, Linea("Termo", 1, 9_000m))));
        Vm.MostrarAnuladas = true;

        await Vm.CargarAsync();

        Vm.Compras[^2].Mes.Titulo.ShouldBe("Noviembre");
        Vm.Compras[^1].Mes.ShouldBe(new MesDeCompras("Noviembre de 2025", null));
    }

    [Fact]
    public async Task Fila_LlevaElDiaLasUnidadesYLasFotos()
    {
        Vm.MostrarAnuladas = true;
        _tienda.Servicio.Guardadas.Add(Compra(1, new(2026, 10, 3), "Temu", 0m, Linea("Termo", 1, 9_000m)));
        await Vm.CargarAsync();

        Vm.Compras.Select(f => (f.Compra.Fecha.Day, f.DiaDeLaSemana, f.Estado)).ShouldBe(
        [
            (21, "lun", "32 unidades"), (12, "sáb", "20 unidades"), (2, "mié", "30 unidades"), (20, "vie", "35 unidades"),
            (5, "jue", "Anulada"), (3, "sáb", "1 unidad"),
        ]);
        Vm.Compras[0].Fotos.ShouldBe([new("Jean clásico azul", "miniaturas/jean.jpg"), new("Bermuda drill", null)]);
        Vm.Compras[0].Lectura.ShouldBe(
            "Textiles del Norte, lunes 21 de diciembre, Jean clásico azul, Bermuda drill, 32 unidades, $ 1.580.000");
        Vm.Compras[4].Lectura.ShouldBe("Calzado Rionegro, jueves 5 de noviembre, Zapato casual, anulada, $ 390.000");
    }

    [Fact]
    public async Task ElegirUna_MuestraSuDetalle()
    {
        await Vm.CargarAsync();

        _tienda.Elegir(11);

        _tienda.Detalle.Compra!.Numero.ShouldBe(11);
    }

    [Fact]
    public async Task Filtros_BuscanDeNuevoYSueltanLaQueYaNoEntra()
    {
        await Vm.CargarAsync();
        _tienda.Elegir(12);

        Vm.Fechas.Seleccionado = Vm.Fechas.Opciones.Single(o => o.Periodo == Periodo.MesAnterior);
        _tienda.Servicio.Filtros[^1].ShouldBe(new FiltroCompras(new(2026, 11, 1), new(2026, 11, 30), string.Empty));
        _tienda.Detalle.Compra!.Numero.ShouldBe(12);

        await EscribirAsync("rionegro");
        _tienda.Servicio.Filtros[^1].Texto.ShouldBe("rionegro");
        Numeros.ShouldBe([11]);
        _tienda.Detalle.HayCompra.ShouldBeFalse();
    }

    [Fact]
    public async Task Anular_ConLaPildoraApagada_SaleDelPanelYElAvisoSigueALaVista()
    {
        TablaSimulada.Conectar(Vm.Compras, () => Vm.CompraSeleccionada = null);
        await Vm.CargarAsync();
        _tienda.Elegir(12);
        _tienda.Dialogos.TextoEscrito = "Se registró dos veces";

        await _tienda.Detalle.AnularCommand.ExecuteAsync(null);

        Numeros.ShouldBe([11, 10, 9]);
        Vm.CompraSeleccionada.ShouldBeNull();
        _tienda.Detalle.HayCompra.ShouldBeFalse();
        _tienda.Detalle.Aviso.EstaVisible.ShouldBeTrue();
        _tienda.Detalle.Aviso.Mensaje.ShouldBe("Compra N° 12 anulada. Las unidades salieron del inventario.");
        Vm.Comprado.ShouldBe("$ 2.720.000");

        // Quien cambia los filtros ya pasó a otra cosa.
        Vm.MostrarAnuladas = true;
        _tienda.Detalle.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task Anular_ConLaPildoraPrendida_SigueElegidaComoAnulada()
    {
        TablaSimulada.Conectar(Vm.Compras, () => Vm.CompraSeleccionada = null);
        Vm.MostrarAnuladas = true;
        await Vm.CargarAsync();
        _tienda.Elegir(12);
        _tienda.Dialogos.TextoEscrito = "Se registró dos veces";

        await _tienda.Detalle.AnularCommand.ExecuteAsync(null);

        Vm.CompraSeleccionada!.Compra.Anulada.ShouldBeTrue();
        _tienda.Detalle.Compra!.Anulada.ShouldBeTrue();
        _tienda.Detalle.Aviso.EstaVisible.ShouldBeTrue();
        _tienda.Servicio.Detalles.ShouldBe(2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(11)]
    public async Task Nueva_ApareceEnLaLista_YSigueElegidaLaQueEstaba(int? elegida)
    {
        TablaSimulada.Conectar(Vm.Compras, () => Vm.CompraSeleccionada = null);
        await Vm.CargarAsync();
        if (elegida is int numero)
        {
            _tienda.Elegir(numero);
        }

        _tienda.Ventanas.Nueva = Compra(13, new(2026, 12, 22), "Temu", 0m, Linea("Termo", 2, 9_000m));
        await Vm.NuevaCommand.ExecuteAsync(null);

        Numeros.ShouldBe([13, 12, 11, 10, 9]);
        (Vm.CompraSeleccionada?.Compra.Numero).ShouldBe(elegida);
        (_tienda.Detalle.Compra?.Numero).ShouldBe(elegida);
        _tienda.ConfirmaElRegistroDe(13);
    }

    // Con el buscador puesto no se ve en la lista: el aviso es lo único que la confirma.
    [Fact]
    public async Task Nueva_QueLosFiltrosEsconden_TambienSeConfirma()
    {
        await Vm.CargarAsync();
        await EscribirAsync("rionegro");
        _tienda.Elegir(11);

        _tienda.Ventanas.Nueva = Compra(13, new(2026, 12, 22), "Temu", 0m, Linea("Termo", 2, 9_000m));
        await Vm.NuevaCommand.ExecuteAsync(null);

        Numeros.ShouldBe([11]);
        _tienda.Detalle.Compra!.Numero.ShouldBe(11);
        _tienda.ConfirmaElRegistroDe(13);
    }

    // Ya está guardada: si la lista no se puede leer otra vez, igual hay que decirlo.
    [Fact]
    public async Task Nueva_SiFallaLaRelectura_YaEstaConfirmada()
    {
        await Vm.CargarAsync();
        _tienda.Servicio.Retener = true;

        _tienda.Ventanas.Nueva = Compra(13, new(2026, 12, 22), "Temu", 0m, Linea("Termo", 2, 9_000m));
        _ = Vm.NuevaCommand.ExecuteAsync(null);

        _tienda.ConfirmaElRegistroDe(13);
    }

    [Fact]
    public async Task Nueva_SiSeCancela_NoVuelveABuscar()
    {
        await Vm.CargarAsync();

        await Vm.NuevaCommand.ExecuteAsync(null);

        _tienda.Ventanas.Abiertas.ShouldBe(1);
        _tienda.Detalle.Aviso.EstaVisible.ShouldBeFalse();
        _tienda.Servicio.Filtros.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Vacio_DistingueSinComprasDeSinResultados()
    {
        var todas = _tienda.Servicio.Guardadas.ToList();
        _tienda.Servicio.Guardadas.Clear();
        await Vm.CargarAsync();
        (Vm.SinCompras, Vm.SinResultados).ShouldBe((true, false));

        // Solo hay una, y está anulada: lo que falta es prender la píldora.
        _tienda.Servicio.Guardadas.Add(todas[^1]);
        await Vm.CargarAsync();
        (Vm.SinCompras, Vm.SinResultados).ShouldBe((false, true));

        Vm.MostrarAnuladas = true;
        (Vm.SinCompras, Vm.SinResultados).ShouldBe((false, false));
        Vm.Comprado.ShouldBe("$ 0");
    }

    [Fact]
    public async Task DosBusquedasCruzadas_MuestraSoloLaUltima()
    {
        await Vm.CargarAsync();
        _tienda.Servicio.Retener = true;

        Vm.MostrarAnuladas = true;
        Vm.MostrarAnuladas = false;
        _tienda.Servicio.Responder(1, _tienda.Numero(12));
        _tienda.Servicio.Responder(0, _tienda.Numero(12), _tienda.Numero(8));
        await Task.Yield();

        Numeros.ShouldBe([12]);
    }

    // Vuelve cuando el resultado ya está en pantalla. Sin interfaz, la búsqueda sigue en otro hilo: contar las consultas no
    // alcanza, porque a la última todavía le falta mostrar lo que encontró.
    private async Task EscribirAsync(string texto)
    {
        var busqueda = new HastaQueTermine();
        var anterior = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(busqueda);
        try
        {
            Vm.Texto = texto;
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(anterior);
        }

        await busqueda.Terminada.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
    }

    // Un async void no devuelve nada que esperar, pero sí le avisa a su contexto cuando termina.
    private sealed class HastaQueTermine : SynchronizationContext
    {
        private readonly TaskCompletionSource _terminada = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Terminada => _terminada.Task;

        public override void OperationCompleted() => _terminada.TrySetResult();
    }
}
