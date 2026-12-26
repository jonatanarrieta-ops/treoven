using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Treoven.Desktop.Ajustes;
using Treoven.Desktop.Balance;
using Treoven.Desktop.Caja;
using Treoven.Desktop.Common;
using Treoven.Desktop.Compras;
using Treoven.Desktop.Gastos;
using Treoven.Desktop.Inicio;
using Treoven.Desktop.Inventario;
using Treoven.Desktop.Productos;
using Treoven.Desktop.Ventas.Clientes;
using Treoven.Desktop.Ventas.Lista;
using Treoven.Desktop.Ventas.Vender;
using Wpf.Ui.Controls;

namespace Treoven.Desktop.Shell;

public sealed partial class MainWindowViewModel(MarcaDelNegocio marca, IDialogos dialogos) : ObservableObject
{
    public MarcaDelNegocio Marca => marca;

    public IReadOnlyList<OpcionDeMenu> Opciones { get; } =
    [
        new("Inicio", SymbolRegular.Home24, typeof(InicioPage)) { EsActual = true },
        new("Vender", SymbolRegular.Cart24, typeof(VenderPage)),
        new("Ventas", SymbolRegular.Receipt24, typeof(VentasPage)),
        new("Clientes", SymbolRegular.People24, typeof(ClientesPage)),
        new("Productos", SymbolRegular.Box24, typeof(ProductosPage), typeof(KardexPage)),
        new("Compras", SymbolRegular.VehicleTruckProfile24, typeof(ComprasPage)),
        new("Gastos", SymbolRegular.Wallet24, typeof(GastosPage)),
        new("Caja", SymbolRegular.Money24, typeof(CajaPage), typeof(DiasDeCajaPage)),
        new("Balance", SymbolRegular.DataBarVertical24, typeof(BalancePage)),
    ];

    public OpcionDeMenu Ajustes { get; } = new("Ajustes", SymbolRegular.Settings24, typeof(AjustesPage));

    [ObservableProperty]
    public partial Type PaginaActual { get; private set; } = typeof(InicioPage);

    public Func<string?>? AdvertenciaDeLaPagina { get; set; }

    [RelayCommand]
    private async Task ElegirAsync(Type pagina)
    {
        if (pagina != PaginaActual
            && AdvertenciaDeLaPagina?.Invoke() is { } advertencia
            && !await dialogos.ConfirmarAsync(
                $"Salir de {Opciones.Append(Ajustes).Single(o => o.EsActual).Texto}", advertencia, "Salir"))
        {
            return;
        }

        IrA(pagina);
    }

    // Ir a la página en la que ya se está no avisa ningún cambio, y lo que hay en ella (una venta a medias) sigue ahí.
    public void IrA(Type pagina)
    {
        OpcionDeMenu[] todas = [.. Opciones, Ajustes];
        var destino = todas.FirstOrDefault(o => o.Pagina == pagina || o.Interiores.Contains(pagina))
            ?? throw new ArgumentException($"La página {pagina} no está en el menú.", nameof(pagina));

        foreach (var opcion in todas)
        {
            opcion.EsActual = opcion == destino;
        }

        PaginaActual = pagina;
    }
}
