using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.Input;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Recibos;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;

namespace Ledger.Desktop.Tests.Ventas.Recibos;

public sealed class ReciboViewModelTests
{
    private const string Copiado = "Copiado. Péguelo en el chat con Ctrl + V.";

    private const string Creando = "Creando el recibo…";

    // CLIPBRD_E_CANT_OPEN: con lo que responde Windows de verdad.
    private const int PortapapelesOcupado = unchecked((int)0x800401D0);

    private static readonly Guid Venta = Guid.CreateVersion7();
    private static readonly Guid Pago = Guid.CreateVersion7();

    private readonly RecibosFalsos _recibos = new();
    private readonly ReciboViewModel _vm;

    public ReciboViewModelTests() => _vm = _recibos.ViewModel();

    [Fact]
    public async Task Copiar_CreaElPdfYLoDejaEnElPortapapeles()
    {
        await MostrarElAbonoAsync();

        await _vm.CopiarCommand.ExecuteAsync(null);

        _recibos.Pedidos.ShouldBe([(Venta, Pago, FormatoDeRecibo.Tirilla)]);
        _recibos.Sistema.Copiados.ShouldBe([RecibosFalsos.Ruta]);
        _vm.Mensaje.ShouldBe(Copiado);
        _vm.Fallo.ShouldBeFalse();
    }

    [Fact]
    public async Task Copiar_ConElPortapapelesOcupado_LoDiceYDejaIntentar()
    {
        await MostrarElAbonoAsync();
        _recibos.Sistema.ErrorAlCopiar = Marshal.GetExceptionForHR(PortapapelesOcupado).ShouldBeOfType<COMException>();

        await _vm.CopiarCommand.ExecuteAsync(null);

        _vm.Mensaje.ShouldBe("No se pudo copiar: otro programa está usando el portapapeles. Intente otra vez.");
        _vm.Fallo.ShouldBeTrue();

        _recibos.Sistema.ErrorAlCopiar = null;
        await _vm.CopiarCommand.ExecuteAsync(null);
        _vm.Mensaje.ShouldBe(Copiado);
        _vm.Fallo.ShouldBeFalse();
    }

    public static TheoryData<Exception> ErroresAlEscribir => [new IOException(), new UnauthorizedAccessException()];

    [Theory]
    [MemberData(nameof(ErroresAlEscribir))]
    public async Task Copiar_ConElPdfAbiertoEnOtroPrograma_LoDiceYNoCopia(Exception error)
    {
        await MostrarElAbonoAsync();
        _recibos.Error = error;

        await _vm.CopiarCommand.ExecuteAsync(null);

        _recibos.Sistema.Copiados.ShouldBeEmpty();
        _vm.Mensaje.ShouldBe("No se pudo guardar el PDF. Si lo tiene abierto en otro programa, ciérrelo e intente otra vez.");
        _vm.Fallo.ShouldBeTrue();

        _recibos.Error = null;
        await _vm.CopiarCommand.ExecuteAsync(null);
        _recibos.Sistema.Copiados.Count.ShouldBe(1);
        _vm.Mensaje.ShouldBe(Copiado);
    }

    [Fact]
    public async Task Copiar_DeUnaVentaQueYaNoExiste_LoDiceYNoCopia()
    {
        await MostrarElAbonoAsync();
        _recibos.Respuesta = Resultado.Fallo<string>("La venta no existe.");

        await _vm.CopiarCommand.ExecuteAsync(null);

        _recibos.Sistema.Copiados.ShouldBeEmpty();
        _vm.Mensaje.ShouldBe("La venta no existe.");
        _vm.Fallo.ShouldBeTrue();
    }

    [Fact]
    public async Task Abrir_AbreElPdfYDiceParaQue()
    {
        await MostrarElAbonoAsync();

        await _vm.AbrirCommand.ExecuteAsync(null);

        _recibos.Sistema.Abiertos.ShouldBe([RecibosFalsos.Ruta]);
        _vm.Mensaje.ShouldBe("Se abrió el PDF: desde ahí lo imprime.");
    }

    [Fact]
    public async Task Abrir_SinProgramaParaPdf_DiceDondeQuedo()
    {
        await MostrarElAbonoAsync();
        _recibos.Sistema.ErrorAlAbrir = new Win32Exception();

        await _vm.AbrirCommand.ExecuteAsync(null);

        _vm.Mensaje.ShouldBe($"El PDF quedó guardado en {RecibosFalsos.Ruta}, pero no se pudo abrir.");
        _vm.Fallo.ShouldBeTrue();
    }

    [Fact]
    public async Task MostrarEnLaCarpeta_LoDejaElegidoAhi()
    {
        await MostrarElAbonoAsync();

        await _vm.MostrarEnLaCarpetaCommand.ExecuteAsync(null);

        _recibos.Sistema.Mostrados.ShouldBe([RecibosFalsos.Ruta]);
        _vm.Mensaje.ShouldBe("Se abrió la carpeta con el recibo.");
    }

    [Fact]
    public async Task MostrarEnLaCarpeta_SiNoSePuede_DiceDondeQuedo()
    {
        await MostrarElAbonoAsync();
        _recibos.Sistema.ErrorAlMostrar = new Win32Exception();

        await _vm.MostrarEnLaCarpetaCommand.ExecuteAsync(null);

        _vm.Mensaje.ShouldBe($"El PDF quedó guardado en {RecibosFalsos.Ruta}, pero no se pudo abrir la carpeta.");
        _vm.Fallo.ShouldBeTrue();
    }

    [Fact]
    public async Task DobleClic_CreaUnSoloPdf()
    {
        await MostrarElAbonoAsync();
        var demora = new TaskCompletionSource();
        _recibos.Demora = demora.Task;

        var primero = _vm.CopiarCommand.ExecuteAsync(null);
        await _vm.CopiarCommand.ExecuteAsync(null);
        await _vm.AbrirCommand.ExecuteAsync(null);
        demora.SetResult();
        await primero;

        _recibos.Pedidos.Count.ShouldBe(1);
        _recibos.Sistema.Copiados.Count.ShouldBe(1);
        _recibos.Sistema.Abiertos.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(FormatoDeRecibo.Tirilla)]
    [InlineData(FormatoDeRecibo.MediaCarta)]
    public async Task Mostrar_EmpiezaEnElFormatoDeAjustes(FormatoDeRecibo formato)
    {
        _recibos.Configuracion.Formato = formato;
        await MostrarElAbonoAsync();
        (_vm.EsTirilla, _vm.EsMediaCarta).ShouldBe((formato == FormatoDeRecibo.Tirilla, formato == FormatoDeRecibo.MediaCarta));

        // El que se eligió para el anterior no se queda para el siguiente.
        (_vm.EsTirilla, _vm.EsMediaCarta) = (!_vm.EsTirilla, !_vm.EsMediaCarta);
        await _vm.MostrarAsync(Venta, null, "Recibo de venta N° 2", "Como quedó ayer: pagó $ 96.000");
        await _vm.CopiarCommand.ExecuteAsync(null);

        _recibos.Pedidos.ShouldBe([(Venta, null, formato)]);
        _recibos.Configuracion.Formato.ShouldBe(formato);
    }

    [Fact]
    public async Task CambiarElFormato_BorraElMensajeYSaleEnElElegido()
    {
        await MostrarElAbonoAsync();
        await _vm.CopiarCommand.ExecuteAsync(null);

        _vm.EsMediaCarta = true;

        _vm.EsTirilla.ShouldBeFalse();
        _vm.Mensaje.ShouldBeEmpty();
        await _vm.AbrirCommand.ExecuteAsync(null);
        _recibos.Pedidos[^1].Formato.ShouldBe(FormatoDeRecibo.MediaCarta);
    }

    [Fact]
    public async Task MostrarOtro_CambiaLosTextosYBorraElMensaje()
    {
        await MostrarElAbonoAsync();
        await _vm.CopiarCommand.ExecuteAsync(null);

        await _vm.MostrarAsync(Venta, null, "Recibo de venta N° 2", "Como quedó ayer: pagó $ 96.000");

        _vm.Titulo.ShouldBe("Recibo de venta N° 2");
        _vm.Detalle.ShouldBe("Como quedó ayer: pagó $\u00a096.000");
        _vm.Mensaje.ShouldBeEmpty();
    }

    // El que se pidió ya no es el que se ve: pegarlo en un chat sería mandar el recibo equivocado.
    [Theory]
    [InlineData("otro")]
    [InlineData("ninguno")]
    [InlineData("formato")]
    public async Task CopiaQueTermina_ConOtroALaVista_NoCopiaNiDiceNada(string cambio)
    {
        await MostrarElAbonoAsync();
        var demora = new TaskCompletionSource();
        _recibos.Demora = demora.Task;
        var copia = _vm.CopiarCommand.ExecuteAsync(null);

        switch (cambio)
        {
            case "otro":
                await _vm.MostrarAsync(Guid.CreateVersion7(), null, "Recibo de venta N° 3", string.Empty);
                break;
            case "ninguno":
                _vm.Olvidar();
                break;
            default:
                _vm.EsMediaCarta = true;
                break;
        }

        demora.SetResult();
        await copia;

        _recibos.Sistema.Copiados.ShouldBeEmpty();
        _vm.Mensaje.ShouldBeEmpty();
    }

    [Fact]
    public async Task ErrorQueLlega_ConOtroALaVista_NoSeLeCuelga()
    {
        await MostrarElAbonoAsync();
        var demora = new TaskCompletionSource();
        (_recibos.Demora, _recibos.Error) = (demora.Task, new IOException());
        var copia = _vm.CopiarCommand.ExecuteAsync(null);

        await _vm.MostrarAsync(Guid.CreateVersion7(), null, "Recibo de venta N° 3", string.Empty);
        demora.SetResult();
        await copia;

        (_vm.Mensaje, _vm.Fallo).ShouldBe((string.Empty, false));
        (_recibos.Demora, _recibos.Error) = (Task.CompletedTask, null);
        await _vm.CopiarCommand.ExecuteAsync(null);
        _vm.Mensaje.ShouldBe(Copiado);
    }

    // Si el clic se perdiera, el portapapeles podría tener todavía el anterior y se pegaría en el chat de este.
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ConUnoCreandose_OtroSeCopiaDeUnaVezYElViejoNoLoToca(bool soloElFormato, bool elViejoFalla)
    {
        const string RutaNueva = @"C:\datos\recibos\Recibo 3.pdf";
        await MostrarElAbonoAsync();
        var (viejo, nuevo) = (new TaskCompletionSource(), new TaskCompletionSource());
        (_recibos.Demora, _recibos.Error) = (viejo.Task, elViejoFalla ? new IOException() : null);
        var copiaVieja = _vm.CopiarCommand.ExecuteAsync(null);

        if (soloElFormato)
        {
            _vm.EsMediaCarta = true;
        }
        else
        {
            await _vm.MostrarAsync(Guid.CreateVersion7(), null, "Recibo de venta N° 3", string.Empty);
        }

        (_recibos.Demora, _recibos.Error, _recibos.Respuesta) = (nuevo.Task, null, Resultado.Exito(RutaNueva));
        var copiaNueva = _vm.CopiarCommand.ExecuteAsync(null);
        _recibos.Pedidos.Count.ShouldBe(2);

        viejo.SetResult();
        await copiaVieja;
        _recibos.Sistema.Copiados.ShouldBeEmpty();
        _vm.Mensaje.ShouldBe(Creando);

        // El viejo no dejó libre el sitio del nuevo: repetir el clic no crea otro.
        await _vm.CopiarCommand.ExecuteAsync(null);
        _recibos.Pedidos.Count.ShouldBe(2);

        nuevo.SetResult();
        await copiaNueva;
        _recibos.Sistema.Copiados.ShouldBe([RutaNueva]);
        _vm.Mensaje.ShouldBe(Copiado);
    }

    [Fact]
    public async Task MientrasSeCrea_LoDice()
    {
        await MostrarElAbonoAsync();
        var demora = new TaskCompletionSource();
        _recibos.Demora = demora.Task;

        var copia = _vm.CopiarCommand.ExecuteAsync(null);
        (_vm.Mensaje, _vm.Creando, _vm.Fallo).ShouldBe((Creando, true, false));

        demora.SetResult();
        await copia;
        (_vm.Mensaje, _vm.Creando, _vm.Fallo).ShouldBe((Copiado, false, false));
    }

    // Lo inesperado lo anota y lo dice el manejador general: el panel no puede quedarse diciendo que lo está creando.
    [Fact]
    public async Task ErrorInesperadoAlCrear_NoSeCallaYDejaIntentar()
    {
        await MostrarElAbonoAsync();
        _recibos.Error = new InvalidOperationException();

        await Should.ThrowAsync<InvalidOperationException>(() => _vm.CopiarCommand.ExecuteAsync(null));

        (_vm.Mensaje, _vm.Creando).ShouldBe((string.Empty, false));
        _recibos.Error = null;
        await _vm.CopiarCommand.ExecuteAsync(null);
        _vm.Mensaje.ShouldBe(Copiado);
    }

    [Fact]
    public async Task SinPoderLeerElFormatoDeAjustes_LoDiceLoAnotaYSePuedeCopiar()
    {
        _recibos.Configuracion.Formato = FormatoDeRecibo.MediaCarta;
        _recibos.Configuracion.Lectura = Task.FromException(new InvalidOperationException());

        await MostrarElAbonoAsync();

        _vm.EsTirilla.ShouldBeTrue();
        _vm.Fallo.ShouldBeTrue();
        _vm.Mensaje.ShouldBe("No se pudo leer el formato de Ajustes: el recibo sale en tirilla. Si lo prefiere, elija media carta.");
        _recibos.Registro.Errores.ShouldHaveSingleItem();

        await _vm.CopiarCommand.ExecuteAsync(null);
        _recibos.Pedidos.ShouldBe([(Venta, Pago, FormatoDeRecibo.Tirilla)]);
        _vm.Mensaje.ShouldBe(Copiado);

        _recibos.Configuracion.Lectura = Task.CompletedTask;
        await MostrarElAbonoAsync();
        _vm.EsMediaCarta.ShouldBeTrue();
        _vm.Mensaje.ShouldBeEmpty();
    }

    // Lo que se toca mientras se lee Ajustes manda: el PDF sale en el formato que se veía, y ese se queda a la vista.
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ClicAntesDeLeerAjustes_SaleEnElFormatoQueSeVeia(bool elige, bool ajustesFalla)
    {
        var (ajustes, demora) = (new TaskCompletionSource(), new TaskCompletionSource());
        _recibos.Configuracion.Lectura = ajustes.Task;
        _recibos.Configuracion.Formato = elige ? FormatoDeRecibo.Tirilla : FormatoDeRecibo.MediaCarta;
        _recibos.Demora = demora.Task;
        var esperado = elige ? FormatoDeRecibo.MediaCarta : FormatoDeRecibo.Tirilla;
        var mostrar = MostrarElAbonoAsync();
        if (elige)
        {
            _vm.EsMediaCarta = true;
        }

        var copia = _vm.CopiarCommand.ExecuteAsync(null);
        if (ajustesFalla)
        {
            ajustes.SetException(new InvalidOperationException());
        }
        else
        {
            ajustes.SetResult();
        }

        await mostrar;
        _vm.Mensaje.ShouldBe(Creando);
        demora.SetResult();
        await copia;

        _recibos.Pedidos.ShouldBe([(Venta, Pago, esperado)]);
        _vm.EsMediaCarta.ShouldBe(elige);
        _recibos.Sistema.Copiados.Count.ShouldBe(1);
        _vm.Mensaje.ShouldBe(Copiado);
        _recibos.Registro.Errores.Count.ShouldBe(ajustesFalla ? 1 : 0);
    }

    [Fact]
    public async Task AjustesDelAnterior_NoCambianElSiguiente()
    {
        var ajustes = new TaskCompletionSource();
        _recibos.Configuracion.Lectura = ajustes.Task;
        var primero = MostrarElAbonoAsync();
        _recibos.Configuracion.Lectura = Task.CompletedTask;
        await _vm.MostrarAsync(Venta, null, "Recibo de venta N° 2", string.Empty);

        ajustes.SetException(new InvalidOperationException());
        await primero;

        _vm.Mensaje.ShouldBeEmpty();
        _recibos.Registro.Errores.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task SinRecibo_LosBotonesNoHacenNada()
    {
        await _vm.CopiarCommand.ExecuteAsync(null);
        await MostrarElAbonoAsync();
        _vm.Olvidar();

        foreach (var comando in new IAsyncRelayCommand[] { _vm.CopiarCommand, _vm.AbrirCommand, _vm.MostrarEnLaCarpetaCommand })
        {
            await comando.ExecuteAsync(null);
        }

        _recibos.Pedidos.ShouldBeEmpty();
        _vm.Titulo.ShouldBeEmpty();
    }

    private Task MostrarElAbonoAsync() =>
        _vm.MostrarAsync(Venta, Pago, "Recibo de abono N° 2-1", "El abono de hoy: pagó $ 20.000 y debe $ 50.000");
}
