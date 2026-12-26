using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ivranoq.Application.Compras;
using Ivranoq.Application.Productos;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Compras;

public sealed partial class ComprasViewModel : ObservableObject
{
    private readonly IServicioDeCompras _compras;
    private readonly IVentanasDeCompras _ventanas;
    private readonly IAlmacenDeImagenes _imagenes;
    private readonly TimeProvider _reloj;
    private readonly EsperaAlEscribir _espera = new();
    private readonly TurnoDeConsulta _turnos = new();
    private readonly RecargaDeLista _recarga = new();
    private bool _cargado;

    public ComprasViewModel(
        IServicioDeCompras compras,
        DetalleCompraViewModel detalle,
        IVentanasDeCompras ventanas,
        IAlmacenDeImagenes imagenes,
        TimeProvider reloj)
    {
        _compras = compras;
        _ventanas = ventanas;
        _imagenes = imagenes;
        _reloj = reloj;
        Fechas = new PeriodoElegido(reloj, Periodos.Opciones, Periodo.UltimosTresMeses);
        Fechas.Cambio += async (_, _) => await BuscarSiYaCargoAsync();
        Detalle = detalle;
        Detalle.Cambio += async (_, _) => await BuscarAsync();
    }

    public DetalleCompraViewModel Detalle { get; }

    public PeriodoElegido Fechas { get; }

    public ObservableCollection<FilaDeCompra> Compras { get; } = [];

    [ObservableProperty]
    public partial string Texto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool MostrarAnuladas { get; set; }

    [ObservableProperty]
    public partial FilaDeCompra? CompraSeleccionada { get; set; }

    [ObservableProperty]
    public partial string Comprado { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Unidades { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Proveedores { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool SinCompras { get; private set; }

    [ObservableProperty]
    public partial bool SinResultados { get; private set; }

    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.GetLocalNow().Date);

    public Task CargarAsync() => BuscarAsync();

    async partial void OnTextoChanged(string value)
    {
        if (await _espera.EsperarAsync())
        {
            await BuscarSiYaCargoAsync();
        }
    }

    async partial void OnMostrarAnuladasChanged(bool value) => await BuscarSiYaCargoAsync();

    async partial void OnCompraSeleccionadaChanged(FilaDeCompra? value)
    {
        if (!_recarga.EnCurso)
        {
            await MostrarDetalleAsync();
        }
    }

    [RelayCommand]
    private async Task NuevaAsync()
    {
        if (await _ventanas.RegistrarAsync() is int numero)
        {
            // La compra ya está guardada, aunque falle la lectura que sigue.
            Detalle.Aviso.MostrarExito($"Compra N° {numero} registrada.");
            await BuscarAsync();
        }
    }

    private async Task BuscarSiYaCargoAsync()
    {
        if (_cargado)
        {
            Detalle.Aviso.Ocultar();
            await BuscarAsync();
        }
    }

    private async Task BuscarAsync()
    {
        int turno = _turnos.Pedir();
        var (desde, hasta) = Fechas.Rango;
        var encontradas = await _compras.BuscarAsync(new FiltroCompras(desde, hasta, Texto, MostrarAnuladas));
        bool hayCompras = encontradas.Count > 0 || await _compras.HayComprasAsync();
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        MostrarCompras(encontradas);
        MostrarCifras([.. encontradas.Where(c => !c.Anulada)]);
        SinCompras = !hayCompras;
        SinResultados = hayCompras && encontradas.Count == 0;
        _cargado = true;

        await MostrarDetalleAsync();
    }

    private void MostrarCompras(IReadOnlyList<CompraResumen> compras)
    {
        Guid? elegida = CompraSeleccionada?.Compra.Id;
        _recarga.Hacer(() =>
        {
            Compras.Reemplazar(CrearFilas(compras));
            CompraSeleccionada = Compras.FirstOrDefault(f => f.Compra.Id == elegida);
        });
    }

    // Si no hay ninguna elegida y falló la última lectura, el panel sigue con la compra de antes y hay que vaciarlo.
    private Task MostrarDetalleAsync() =>
        CompraSeleccionada?.Compra.Id == Detalle.CompraPedida && (CompraSeleccionada is not null || !Detalle.HayCompra)
            ? Task.CompletedTask
            : Detalle.CargarAsync(CompraSeleccionada?.Compra.Id);

    private IEnumerable<FilaDeCompra> CrearFilas(IEnumerable<CompraResumen> compras) => compras
        .GroupBy(c => (c.Fecha.Year, c.Fecha.Month))
        .SelectMany(mes =>
        {
            var titulo = CrearMes([.. mes]);
            return mes.Select(c => new FilaDeCompra(c, titulo, Hoy, [.. c.Muestra.Select(p => FotoDeMuestra.De(p, _imagenes))]));
        });

    private MesDeCompras CrearMes(List<CompraResumen> compras)
    {
        var vigentes = compras.Where(c => !c.Anulada).ToList();
        return new MesDeCompras(
            FechasEnTexto.Mes(compras[0].Fecha, Hoy),
            vigentes.Count == 0 ? null : FormatoMoneda.Formatear(vigentes.Sum(c => c.Total)));
    }

    private void MostrarCifras(List<CompraResumen> vigentes)
    {
        Comprado = FormatoMoneda.Formatear(vigentes.Sum(c => c.Total));
        Unidades = $"{vigentes.Sum(c => c.Unidades):N0}";
        Proveedores = $"{vigentes.Select(c => c.Proveedor).Distinct().Count():N0}";
    }
}
