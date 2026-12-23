using Ledger.Desktop.Caja;
using static Ledger.Desktop.Tests.Caja.CajaDePrueba;

namespace Ledger.Desktop.Tests.Caja;

// Abrir, mover plata y volver a abrir: una sola a la vez, y siempre sobre la caja del día.
public sealed class OperacionesDeCajaTests
{
    [Fact]
    public async Task Reabrir_SiNoSeConfirma_NoHaceNada()
    {
        var caja = await CargarAsync(CerradaHoy());
        caja.Dialogos.Confirmar = false;

        await caja.ViewModel.ReabrirCommand.ExecuteAsync(null);

        caja.Servicio.Reabiertas.ShouldBe(0);
        caja.ViewModel.Vista.ShouldBe(VistaDeCaja.Cerrada);
    }

    [Fact]
    public async Task AbrirDosVecesSeguidas_LlamaUnaSolaVez()
    {
        var caja = await CargarAsync(SinAbrir());
        var espera = new TaskCompletionSource();
        caja.Servicio.Espera = espera.Task;
        caja.Servicio.AlHacer = _ => Abierta();

        var primera = caja.ViewModel.AbrirCommand.ExecuteAsync(null);
        // Con límite: sin la guarda, esperaría para siempre a la primera.
        await caja.ViewModel.AbrirCommand.ExecuteAsync(null)
            .WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        espera.SetResult();
        await primera;
        await caja.ViewModel.AbrirCommand.ExecuteAsync(null);

        caja.Servicio.Abiertas.ShouldBe([100_000m]);
        caja.ViewModel.Vista.ShouldBe(VistaDeCaja.Abierta);
    }

    [Fact]
    public async Task MientrasSeMuevePlata_NoSePuedeAbrirLaVentanaOtraVez()
    {
        var caja = await CargarAsync(Abierta());
        var ventana = new TaskCompletionSource<bool>();
        caja.Ventanas.Ventana = ventana.Task;

        var primera = caja.ViewModel.MoverPlataCommand.ExecuteAsync(null);
        // Con límite: sin la guarda, esperaría para siempre a la primera.
        await caja.ViewModel.MoverPlataCommand.ExecuteAsync(null)
            .WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        caja.Servicio.Lecturas.ShouldBe(1);
        ventana.SetResult(true);
        await primera;

        caja.Ventanas.Movidas.ShouldBe([430_000m]);
        caja.Servicio.Lecturas.ShouldBe(2);
    }

    [Theory]
    [InlineData("")]
    [InlineData("cien mil")]
    [InlineData("45.50")]
    public async Task Abrir_ConTextoNoEntendido_LoDice(string texto)
    {
        var caja = await CargarAsync(SinAbrir());
        int porCorregir = 0;
        caja.ViewModel.BasePorCorregir += (_, _) => porCorregir++;
        caja.ViewModel.Base = texto;

        await caja.ViewModel.AbrirCommand.ExecuteAsync(null);

        caja.Servicio.Abiertas.ShouldBeEmpty();
        caja.ViewModel.Aviso.Mensaje.ShouldBe(
            "Escriba con cuánta plata empieza, por ejemplo 100.000. Si el cajón está vacío, escriba 0.");
        (caja.ViewModel.Aviso.EstaVisible, caja.ViewModel.Base, porCorregir).ShouldBe((true, texto, 1));

        caja.ViewModel.Base = "0";
        caja.ViewModel.Aviso.EstaVisible.ShouldBeFalse();
        await caja.ViewModel.AbrirCommand.ExecuteAsync(null);
        caja.Servicio.Abiertas.ShouldBe([0m]);
    }

    [Fact]
    public async Task AlFallarElServicio_MuestraElErrorYRelee()
    {
        var caja = await CargarAsync(SinAbrir());
        caja.ViewModel.Base = "80.000";
        caja.Servicio.Error = "La plata para empezar no puede ser negativa.";

        await caja.ViewModel.AbrirCommand.ExecuteAsync(null);

        (caja.ViewModel.Aviso.EstaVisible, caja.ViewModel.Aviso.Mensaje).ShouldBe((true, "La plata para empezar no puede ser negativa."));
        caja.ViewModel.Base.ShouldBe("80.000");
        caja.Servicio.Lecturas.ShouldBe(2);
    }

    // El error inesperado lo dice el programa; la pantalla no se queda bloqueada ni con lo de antes.
    [Fact]
    public async Task ConUnaFallaInesperada_ReleeYSePuedeSeguir()
    {
        var caja = await CargarAsync(SinAbrir());
        caja.Servicio.Excepcion = new InvalidOperationException("índice repetido");
        caja.Servicio.Estado = Abierta();

        await Should.ThrowAsync<InvalidOperationException>(() => caja.ViewModel.AbrirCommand.ExecuteAsync(null));
        caja.ViewModel.Vista.ShouldBe(VistaDeCaja.Abierta);

        await caja.ViewModel.MoverPlataCommand.ExecuteAsync(null);
        caja.Ventanas.Movidas.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task AlPasarLaMedianoche_LaAbiertaQuedaSinCerrar()
    {
        var caja = await CargarAsync(Abierta());
        await caja.ViewModel.RevisarElDiaAsync();
        caja.Servicio.Lecturas.ShouldBe(1);

        PasarLaMedianoche(caja);
        await caja.ViewModel.RevisarElDiaAsync();

        caja.ViewModel.Vista.ShouldBe(VistaDeCaja.SinCerrar);
        caja.ViewModel.Subtitulo.ShouldBe("Miércoles 23 de diciembre, sin abrir");
        caja.ViewModel.TituloDeLaSinCerrar.ShouldBe("La caja del martes 22 quedó sin cerrar");
    }

    // La ventana nunca perdió el foco: lo primero que se toca al otro día es el botón.
    [Fact]
    public async Task MoverPlataPasadaLaMedianoche_NoAbreLaVentana()
    {
        var caja = await CargarAsync(Abierta());
        PasarLaMedianoche(caja);

        await caja.ViewModel.MoverPlataCommand.ExecuteAsync(null);

        caja.Ventanas.Movidas.ShouldBeEmpty();
        caja.ViewModel.Vista.ShouldBe(VistaDeCaja.SinCerrar);
    }

    // Lo que ya se había escrito no se cambia al releer; al abrir se vuelve a proponer lo guardado.
    [Fact]
    public async Task AlOtroDia_ProponeLaBaseDeLaUltimaCaja()
    {
        var caja = await CargarAsync(SinAbrir());
        caja.ViewModel.Base = "80000";
        await caja.ViewModel.CargarAsync();
        caja.ViewModel.Base.ShouldBe("80000");

        caja.Servicio.AlHacer = _ => Abierta(baseInicial: 80_000m);
        await caja.ViewModel.AbrirCommand.ExecuteAsync(null);
        caja.Servicio.Estado = SinAbrir() with { BaseSugerida = 80_000m };
        await caja.ViewModel.CargarAsync();

        caja.ViewModel.Base.ShouldBe("80.000");
    }

    [Fact]
    public async Task CerrarLaDeHoy_MuestraSuResultado()
    {
        var caja = await CargarAsync(Abierta());
        var ventana = new TaskCompletionSource<bool>();
        caja.Ventanas.Ventana = ventana.Task;

        var cierre = caja.ViewModel.CerrarCommand.ExecuteAsync(null);
        caja.Ventanas.Cerradas.ShouldBe([(caja.Servicio.Estado.DeHoy!, caja.Servicio.Estado)]);
        caja.Servicio.Estado = CerradaHoy();
        ventana.SetResult(true);
        await cierre;

        caja.ViewModel.Vista.ShouldBe(VistaDeCaja.Cerrada);
        caja.ViewModel.Cierre!.Contado.ShouldBe("$ 428.000");
    }

    [Fact]
    public async Task CerrarLaPendiente_DejaAbrirLaDeHoy()
    {
        var caja = await CargarAsync(SinCerrar() with { Hechos = [Hechos[^1]] });
        caja.ViewModel.TextoDeCerrarLaPendiente.ShouldBe("Cerrar la del lunes");
        var conLaPendiente = caja.Servicio.Estado;
        var ventana = new TaskCompletionSource<bool>();
        caja.Ventanas.Ventana = ventana.Task;

        var cierre = caja.ViewModel.CerrarLaPendienteCommand.ExecuteAsync(null);
        caja.Servicio.Estado = SinAbrir();
        ventana.SetResult(true);
        await cierre;

        caja.Ventanas.Cerradas.ShouldBe([(conLaPendiente.SinCerrar!, conLaPendiente)]);
        caja.ViewModel.Vista.ShouldBe(VistaDeCaja.SinAbrir);
    }

    // Una copia vieja de la caja podría deshacer un cierre: mientras una operación sigue, las demás esperan.
    [Fact]
    public async Task ConUnaOperacionEnCurso_LasDemasNoEmpiezan()
    {
        var caja = await CargarAsync(Abierta());
        var ventana = new TaskCompletionSource<bool>();
        caja.Ventanas.Ventana = ventana.Task;

        Task[] alCerrar =
        [
            caja.ViewModel.CerrarCommand.ExecuteAsync(null),
            caja.ViewModel.CerrarCommand.ExecuteAsync(null),
            caja.ViewModel.MoverPlataCommand.ExecuteAsync(null),
            caja.ViewModel.ReabrirCommand.ExecuteAsync(null),
            caja.ViewModel.AbrirCommand.ExecuteAsync(null),
        ];
        ventana.SetResult(false);
        await Task.WhenAll(alCerrar);
        (caja.Ventanas.Cerradas.Count, caja.Ventanas.Movidas.Count).ShouldBe((1, 0));

        ventana = new TaskCompletionSource<bool>();
        caja.Ventanas.Ventana = ventana.Task;
        Task[] alMover =
        [
            caja.ViewModel.MoverPlataCommand.ExecuteAsync(null), caja.ViewModel.CerrarCommand.ExecuteAsync(null),
        ];
        ventana.SetResult(false);
        await Task.WhenAll(alMover);
        (caja.Ventanas.Cerradas.Count, caja.Ventanas.Movidas.Count).ShouldBe((1, 1));
        (caja.Servicio.Abiertas.Count, caja.Servicio.Reabiertas).ShouldBe((0, 0));
    }

    [Fact]
    public async Task CerrarPasadaLaMedianoche_NoAbreLaVentana()
    {
        var caja = await CargarAsync(Abierta());
        PasarLaMedianoche(caja);

        await caja.ViewModel.CerrarCommand.ExecuteAsync(null);

        caja.Ventanas.Cerradas.ShouldBeEmpty();
        (caja.ViewModel.Vista, caja.ViewModel.TextoDeCerrarLaPendiente).ShouldBe((VistaDeCaja.SinCerrar, "Cerrar la del martes"));
    }

    private static void PasarLaMedianoche(CajaDePrueba caja)
    {
        caja.Reloj.Ahora = caja.Reloj.Ahora.AddHours(8);
        caja.Servicio.Estado = SinAbrir() with { Hoy = Hoy.AddDays(1), SinCerrar = caja.Servicio.Estado.DeHoy };
    }

    private static async Task<CajaDePrueba> CargarAsync(Application.Caja.EstadoDeCaja estado)
    {
        var caja = new CajaDePrueba(estado);
        await caja.ViewModel.CargarAsync();
        return caja;
    }
}
