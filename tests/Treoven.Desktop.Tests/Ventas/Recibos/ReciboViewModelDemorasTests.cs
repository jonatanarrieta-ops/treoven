using System.IO;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Ventas.Recibos;
using Treoven.Domain.Common;
using Treoven.Domain.Configuracion;

namespace Treoven.Desktop.Tests.Ventas.Recibos;

public sealed class ReciboViewModelDemorasTests
{
    private const string Copiado = "Copiado. Péguelo en el chat con Ctrl + V.";
    private const string Creando = "Creando el recibo…";

    private static readonly Guid Venta = Guid.CreateVersion7();
    private static readonly Guid Pago = Guid.CreateVersion7();

    private readonly RecibosFalsos _recibos = new();
    private readonly ReciboViewModel _vm;

    public ReciboViewModelDemorasTests() => _vm = _recibos.ViewModel();

    // Si el clic se perdiera, se pegaría en este chat el recibo anterior, que sigue en el portapapeles.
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

        // El viejo, al terminar, no dejó libre el sitio del nuevo.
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

    private Task MostrarElAbonoAsync() =>
        _vm.MostrarAsync(Venta, Pago, "Recibo de abono N° 2-1", "El abono de hoy: pagó $ 20.000 y debe $ 50.000");
}
