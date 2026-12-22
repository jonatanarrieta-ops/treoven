using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Desktop.Balance;
using Ledger.Desktop.Common;
using Ledger.Desktop.Compras;
using Ledger.Desktop.Configuracion;
using Ledger.Desktop.Gastos;
using Ledger.Desktop.Inicio;
using Ledger.Desktop.Productos;
using Ledger.Desktop.Respaldos;
using Ledger.Desktop.Ventas;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Shell;

public sealed partial class MainWindowViewModel(MarcaDelNegocio marca) : ObservableObject
{
    public MarcaDelNegocio Marca => marca;

    public IReadOnlyList<OpcionDeMenu> Opciones { get; } =
    [
        new("Inicio", SymbolRegular.Home24, typeof(InicioPage)) { EsActual = true },
        new("Vender", SymbolRegular.Cart24, typeof(RealizarVentaPage)),
        new("Ventas", SymbolRegular.Receipt24, typeof(VerVentasPage)),
        new("Clientes", SymbolRegular.People24, typeof(ClientesPage)),
        new("Productos", SymbolRegular.Box24, typeof(ProductosPage)),
        new("Compras", SymbolRegular.VehicleTruckProfile24, typeof(ComprasPage)),
        new("Gastos", SymbolRegular.Wallet24, typeof(GastosPage)),
        new("Balance", SymbolRegular.DataBarVertical24, typeof(BalancePage)),
        new("Respaldos", SymbolRegular.ShieldCheckmark24, typeof(RespaldosPage)),
    ];

    public OpcionDeMenu Ajustes { get; } = new("Ajustes", SymbolRegular.Settings24, typeof(ConfiguracionPage));

    [ObservableProperty]
    public partial Type PaginaActual { get; private set; } = typeof(InicioPage);

    // Ir a la página en la que ya se está no avisa ningún cambio: lo que hay en ella (una venta a medias) sigue ahí.
    [RelayCommand]
    public void IrA(Type pagina)
    {
        OpcionDeMenu[] todas = [.. Opciones, Ajustes];
        var destino = todas.FirstOrDefault(o => o.Pagina == pagina)
            ?? throw new ArgumentException($"La página {pagina} no está en el menú.", nameof(pagina));

        foreach (var opcion in todas)
        {
            opcion.EsActual = opcion == destino;
        }

        PaginaActual = pagina;
    }
}
