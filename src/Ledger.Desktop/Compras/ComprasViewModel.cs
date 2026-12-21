using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Compras;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Compras;

public sealed partial class ComprasViewModel(
    IServicioDeCompras compras, IVentanasDeCompras ventanas, TimeProvider reloj) : ObservableObject
{
    private readonly TurnoDeConsulta _turnos = new();
    private bool _cargado;

    public ObservableCollection<CompraResumen> Compras { get; } = [];

    public ObservableCollection<Opcion> Proveedores { get; } = [];

    [ObservableProperty]
    public partial DateTime? Desde { get; set; }

    [ObservableProperty]
    public partial DateTime? Hasta { get; set; }

    [ObservableProperty]
    public partial Opcion? ProveedorSeleccionado { get; set; }

    [ObservableProperty]
    public partial bool MostrarAnuladas { get; set; }

    public bool SinResultados => _cargado && Compras.Count == 0;

    [ObservableProperty]
    public partial string TotalComprado { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CantidadDeCompras { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string UnidadesCompradas { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ProveedoresDistintos { get; set; } = string.Empty;

    public async Task CargarAsync()
    {
        if (!_cargado)
        {
            var hoy = reloj.GetLocalNow().Date;
            Desde = new DateTime(hoy.Year, hoy.Month, 1);
        }

        await CargarProveedoresAsync();
        await BuscarAsync();
        _cargado = true;
        OnPropertyChanged(nameof(SinResultados));
    }

    async partial void OnDesdeChanged(DateTime? value) => await BuscarSiCargadoAsync();

    async partial void OnHastaChanged(DateTime? value) => await BuscarSiCargadoAsync();

    async partial void OnProveedorSeleccionadoChanged(Opcion? value) => await BuscarSiCargadoAsync();

    async partial void OnMostrarAnuladasChanged(bool value) => await BuscarSiCargadoAsync();

    [RelayCommand]
    private async Task NuevaAsync()
    {
        if (await ventanas.RegistrarAsync())
        {
            await CargarProveedoresAsync();
            await BuscarAsync();
        }
    }

    [RelayCommand]
    private async Task VerAsync(CompraResumen? compra)
    {
        if (compra is not null && await ventanas.VerAsync(compra.Id))
        {
            await BuscarAsync();
        }
    }

    [RelayCommand]
    private async Task VerTodoAsync()
    {
        _cargado = false;
        Desde = null;
        Hasta = null;
        _cargado = true;
        await BuscarAsync();
    }

    private async Task BuscarSiCargadoAsync()
    {
        if (_cargado)
        {
            await BuscarAsync();
        }
    }

    private async Task CargarProveedoresAsync()
    {
        Guid? seleccionado = ProveedorSeleccionado?.Id;
        bool cargadoAntes = _cargado;
        _cargado = false;

        Proveedores.Clear();
        Proveedores.Add(new Opcion(null, "Todos los proveedores"));
        foreach (var proveedor in await compras.ListarProveedoresAsync())
        {
            Proveedores.Add(new Opcion(proveedor.Id, proveedor.Nombre));
        }

        ProveedorSeleccionado = Proveedores.FirstOrDefault(p => p.Id == seleccionado) ?? Proveedores[0];
        _cargado = cargadoAntes;
    }

    private async Task BuscarAsync()
    {
        var filtro = new FiltroCompras(
            Desde is DateTime d ? DateOnly.FromDateTime(d) : null,
            Hasta is DateTime h ? DateOnly.FromDateTime(h) : null,
            ProveedorSeleccionado?.Id,
            MostrarAnuladas);

        int turno = _turnos.Pedir();
        var encontradas = await compras.BuscarAsync(filtro);
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        Compras.Reemplazar(encontradas);

        var vigentes = Compras.Where(c => !c.Anulada).ToList();
        string cantidad = vigentes.Count == 1 ? "1 compra" : $"{vigentes.Count} compras";
        string aclaracion = vigentes.Count < Compras.Count ? " (las anuladas no suman)" : string.Empty;
        TotalComprado = FormatoMoneda.Formatear(vigentes.Sum(c => c.Total));
        CantidadDeCompras = cantidad + aclaracion;
        int unidades = vigentes.Sum(c => c.Unidades);
        UnidadesCompradas = unidades == 1 ? "1 unidad" : $"{unidades} unidades";
        int proveedores = vigentes.Select(c => c.Proveedor).Distinct(StringComparer.CurrentCultureIgnoreCase).Count();
        ProveedoresDistintos = proveedores == 1 ? "1 proveedor" : $"{proveedores} proveedores";
        OnPropertyChanged(nameof(SinResultados));
    }
}
