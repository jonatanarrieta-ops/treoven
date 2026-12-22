using System.Globalization;
using System.Windows.Input;
using Ledger.Desktop.Inventario;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Tests.Inventario;

public sealed class AjusteDeStockViewModelTests
{
    private readonly InventarioFalso _inventario = new();
    private readonly Cronometro _reloj = new();
    private readonly AjusteDeStockViewModel _ajuste;
    private int _registrados;

    public AjusteDeStockViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _ajuste = new AjusteDeStockViewModel(_inventario, _reloj) { ProductoId = _inventario.Producto.Id };
        _ajuste.Registrado += (_, _) => _registrados++;
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, -2)]
    public async Task Ajustar_EnviaLaCantidadConElSentidoElegido(bool entra, int esperado)
    {
        await RegistrarAsync(" 2 ", "Conteo físico", entra);

        _inventario.Ajustes.ShouldBe([(_inventario.Producto.Id, esperado, "Conteo físico")]);
        _registrados.ShouldBe(1);
        _ajuste.Cantidad.ShouldBeEmpty();
        _ajuste.Motivo.ShouldBeEmpty();
        _ajuste.Aviso.Mensaje.ShouldBe("Ajuste registrado.");
        _ajuste.Aviso.Severidad.ShouldBe(InfoBarSeverity.Success);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("dos")]
    public async Task Ajustar_CantidadInvalida_AvisaSinLlamarAlServicio(string cantidad)
    {
        await RegistrarAsync(cantidad, "Daño");

        _inventario.Ajustes.ShouldBeEmpty();
        _ajuste.Aviso.Mensaje.ShouldContain("número entero mayor que cero");
        _registrados.ShouldBe(0);
    }

    // Un lector de barras con el cursor en "Unid." escribe ahí el código.
    [Theory]
    [InlineData("1000000", true)]
    [InlineData("77012345", false)]
    public async Task Ajustar_MasUnidadesDeLasPosibles_AvisaSinLlamarAlServicio(string cantidad, bool entra)
    {
        await RegistrarAsync(cantidad, "Conteo físico", entra);

        _inventario.Ajustes.ShouldBeEmpty();
        (_ajuste.Aviso.Mensaje, _ajuste.Cantidad).ShouldBe(("La cantidad no puede pasar de 999.999.", cantidad));

        await RegistrarAsync("999999", "Conteo físico");
        _inventario.Ajustes.ShouldHaveSingleItem().Cantidad.ShouldBe(999_999);
    }

    [Fact]
    public async Task Ajustar_ErrorDelServicio_SeMuestraYConservaLoEscrito()
    {
        await RegistrarAsync("90", "Pérdida", entra: false);

        _ajuste.Aviso.Mensaje.ShouldBe("No se pueden sacar 90 unidades: solo hay 26.");
        _ajuste.Aviso.Severidad.ShouldBe(InfoBarSeverity.Error);
        _ajuste.Cantidad.ShouldBe("90");
        _ajuste.Motivo.ShouldBe("Pérdida");
        _registrados.ShouldBe(0);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Ajustar_SinMotivo_Avisa(string motivo)
    {
        await RegistrarAsync("2", motivo);

        _ajuste.Aviso.Mensaje.ShouldBe("Escriba el motivo del ajuste.");
        _ajuste.Cantidad.ShouldBe("2");
        _inventario.Producto.StockActual.ShouldBe(26);
        _registrados.ShouldBe(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Ajustar_DosVecesSeguidas_RegistraUnaSola(bool elSegundoLlegaMientrasSeGuarda)
    {
        var guardado = new TaskCompletionSource();
        _inventario.Guardado = guardado.Task;
        _ajuste.Cantidad = "2";
        _ajuste.Motivo = "Conteo físico";

        ComoElBoton(_ajuste.RegistrarCommand);
        var primero = _ajuste.RegistrarCommand.ExecutionTask!;
        if (!elSegundoLlegaMientrasSeGuarda)
        {
            guardado.SetResult();
            await primero;
        }

        ComoElBoton(_ajuste.RegistrarCommand);
        guardado.TrySetResult();
        await primero;

        _inventario.Ajustes.ShouldHaveSingleItem();
        _inventario.Producto.StockActual.ShouldBe(28);
        _registrados.ShouldBe(1);

        // El segundo clic encuentra el formulario vacío: que no tape la confirmación con un error.
        _ajuste.Aviso.Mensaje.ShouldBe("Ajuste registrado.");
    }

    // Ya no es el segundo toque de un doble clic: si no respondiera, parecería que registró otro.
    [Fact]
    public async Task Ajustar_VacioUnRatoDespuesDeRegistrar_AvisaQueFaltaLaCantidad()
    {
        await RegistrarAsync("2", "Conteo físico");

        _reloj.Pasado = TimeSpan.FromSeconds(2);
        ComoElBoton(_ajuste.RegistrarCommand);

        _inventario.Ajustes.ShouldHaveSingleItem();
        _ajuste.Aviso.Severidad.ShouldBe(InfoBarSeverity.Error);
        _ajuste.Aviso.Mensaje.ShouldContain("número entero mayor que cero");
    }

    private static void ComoElBoton(ICommand comando)
    {
        if (comando.CanExecute(null))
        {
            comando.Execute(null);
        }
    }

    private Task RegistrarAsync(string cantidad, string motivo, bool entra = true)
    {
        _ajuste.EsEntrada = entra;
        _ajuste.Cantidad = cantidad;
        _ajuste.Motivo = motivo;
        return _ajuste.RegistrarCommand.ExecuteAsync(null);
    }

    private sealed class Cronometro : TimeProvider
    {
        public TimeSpan Pasado { get; set; }

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => Pasado.Ticks;
    }
}
