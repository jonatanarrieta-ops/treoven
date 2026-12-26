using Treoven.Desktop.Ajustes;
using Treoven.Desktop.Balance;
using Treoven.Desktop.Caja;
using Treoven.Desktop.Common;
using Treoven.Desktop.Compras;
using Treoven.Desktop.Gastos;
using Treoven.Desktop.Inicio;
using Treoven.Desktop.Inventario;
using Treoven.Desktop.Productos;
using Treoven.Desktop.Shell;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Ventas.Clientes;
using Treoven.Desktop.Ventas.Lista;
using Treoven.Desktop.Ventas.Vender;
using Microsoft.Extensions.Logging.Abstractions;

namespace Treoven.Desktop.Tests.Shell;

public class MainWindowViewModelTests
{
    private readonly DialogosFalsos _dialogos = new();
    private readonly MainWindowViewModel _menu;

    public MainWindowViewModelTests() => _menu = new MainWindowViewModel(
        new MarcaDelNegocio(new ConfiguracionFalsa(), new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance), _dialogos);

    [Fact]
    public void Opciones_VanEnElOrdenAcordado()
    {
        _menu.Opciones.Select(o => (o.Texto, o.Pagina)).ShouldBe(
        [
            ("Inicio", typeof(InicioPage)),
            ("Vender", typeof(VenderPage)),
            ("Ventas", typeof(VentasPage)),
            ("Clientes", typeof(ClientesPage)),
            ("Productos", typeof(ProductosPage)),
            ("Compras", typeof(ComprasPage)),
            ("Gastos", typeof(GastosPage)),
            ("Caja", typeof(CajaPage)),
            ("Balance", typeof(BalancePage)),
        ]);
        _menu.Ajustes.Texto.ShouldBe("Ajustes");
        _menu.Ajustes.Pagina.ShouldBe(typeof(AjustesPage));
        _menu.Opciones.ShouldNotContain(_menu.Ajustes);
    }

    [Fact]
    public void AlAbrir_EstaEnInicio()
    {
        _menu.PaginaActual.ShouldBe(typeof(InicioPage));
        Marcadas().ShouldBe(["Inicio"]);
    }

    [Fact]
    public void IrA_MarcaSoloEsaOpcion()
    {
        _menu.IrA(typeof(ProductosPage));

        _menu.PaginaActual.ShouldBe(typeof(ProductosPage));
        Marcadas().ShouldBe(["Productos"]);
    }

    [Fact]
    public void IrA_LaPaginaActual_NoVuelveANavegar()
    {
        _menu.IrA(typeof(VenderPage));
        var avisados = new List<string?>();
        _menu.PropertyChanged += (_, e) => avisados.Add(e.PropertyName);

        _menu.IrA(typeof(VenderPage));

        avisados.ShouldBeEmpty();
        Marcadas().ShouldBe(["Vender"]);
    }

    [Fact]
    public void IrA_Ajustes_DesmarcaLasDemas()
    {
        _menu.IrA(_menu.Ajustes.Pagina);

        _menu.PaginaActual.ShouldBe(_menu.Ajustes.Pagina);
        Marcadas().ShouldBe(["Ajustes"]);
    }

    [Fact]
    public void IrA_AUnaPaginaInterior_MarcaSuOpcion()
    {
        _menu.IrA(typeof(KardexPage));

        _menu.PaginaActual.ShouldBe(typeof(KardexPage));
        Marcadas().ShouldBe(["Productos"]);

        _menu.IrA(typeof(ProductosPage));

        _menu.PaginaActual.ShouldBe(typeof(ProductosPage));
        Marcadas().ShouldBe(["Productos"]);
    }

    [Theory]
    [InlineData(true, "Vender")]
    [InlineData(false, "Ajustes")]
    public async Task Elegir_ConAlgoSinGuardar_PreguntaYSoloSaleSiSeConfirma(bool confirmar, string esperada)
    {
        _menu.IrA(typeof(AjustesPage));
        _menu.AdvertenciaDeLaPagina = () => "Falta anotar el código.";
        _dialogos.Confirmar = confirmar;

        await _menu.ElegirCommand.ExecuteAsync(typeof(AjustesPage));
        _dialogos.Preguntas.ShouldBe(0);
        await _menu.ElegirCommand.ExecuteAsync(typeof(VenderPage));

        _dialogos.UltimoMensaje.ShouldBe("Falta anotar el código.");
        Marcadas().ShouldBe([esperada]);
    }

    [Fact]
    public async Task Elegir_SinNadaPendiente_NoPregunta()
    {
        _menu.AdvertenciaDeLaPagina = () => null;

        await _menu.ElegirCommand.ExecuteAsync(typeof(VenderPage));

        _dialogos.Preguntas.ShouldBe(0);
        _menu.PaginaActual.ShouldBe(typeof(VenderPage));
    }

    [Fact]
    public void IrA_UnaPaginaQueNoEstaEnElMenu_LanzaArgumentException()
    {
        Should.Throw<ArgumentException>(() => _menu.IrA(typeof(string)));

        _menu.PaginaActual.ShouldBe(typeof(InicioPage));
        Marcadas().ShouldBe(["Inicio"]);
    }

    private IEnumerable<string> Marcadas() =>
        _menu.Opciones.Append(_menu.Ajustes).Where(o => o.EsActual).Select(o => o.Texto);
}
