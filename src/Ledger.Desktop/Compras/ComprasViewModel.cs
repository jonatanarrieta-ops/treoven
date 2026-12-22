using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Compras;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Compras;

// La lista de compras agrupada por mes. Lo que se hace con la elegida está en DetalleCompraViewModel.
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

    // Las tres cifras son de lo que se ve en la lista, sin las anuladas.
    [ObservableProperty]
    public partial string Comprado { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Unidades { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Proveedores { get; private set; } = string.Empty;

    // Ninguna guardada, ni siquiera anulada.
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
        // Al refrescar, la lista suelta la compra elegida y luego se vuelve a elegir: el detalle (y su aviso) no se toca.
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
            // Va antes de volver a leer: con los filtros puestos puede no verse en la lista, y si la lectura falla ya está
            // guardada.
            Detalle.Aviso.MostrarExito($"Compra N° {numero} registrada.");
            await BuscarAsync();
        }
    }

    private async Task BuscarSiYaCargoAsync()
    {
        if (_cargado)
        {
            // Quien cambia los filtros ya pasó a otra cosa: el aviso de lo último que hizo hablaría de una compra que no está.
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

        // Se cierra el detalle si la elegida ya no entra en los filtros.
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

    // Se compara con la última que se pidió y no con la que se ve: esa puede estar por cambiar.
    private Task MostrarDetalleAsync() =>
        CompraSeleccionada?.Compra.Id == Detalle.CompraPedida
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
