using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Ventas;

namespace Ledger.Desktop.Ventas.Clientes;

// La cartera en tarjetas (RF-CRE-05). Lo que se hace con el cliente elegido está en EditorDeClienteViewModel.
public sealed partial class ClientesViewModel : ObservableObject
{
    private readonly IServicioDeClientes _clientes;
    private readonly TimeProvider _reloj;
    private readonly EsperaAlEscribir _espera;
    private readonly TurnoDeConsulta _turnos = new();
    private bool _cargado;
    private bool _quitandoFiltros;
    private Guid? _porMostrar;

    public ClientesViewModel(IServicioDeClientes clientes, EditorDeClienteViewModel editor, TimeProvider reloj)
    {
        _clientes = clientes;
        _reloj = reloj;
        _espera = new EsperaAlEscribir(reloj);
        Editor = editor;
        Editor.Cambio += async (_, nuevo) =>
        {
            _porMostrar = nuevo;
            await BuscarAsync();
        };
    }

    public EditorDeClienteViewModel Editor { get; }

    [ObservableProperty]
    public partial IReadOnlyList<TarjetaDeCliente> Clientes { get; private set; } = [];

    [ObservableProperty]
    public partial string Texto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool SoloQueDeben { get; set; }

    // Las cifras son de toda la cartera, sin importar los filtros.
    [ObservableProperty]
    public partial string LeDeben { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial int ClientesQueDeben { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayVencidos))]
    public partial int ClientesVencidos { get; private set; }

    [ObservableProperty]
    public partial bool SinResultados { get; private set; }

    [ObservableProperty]
    public partial string MensajeVacio { get; private set; } = string.Empty;

    public string NombreDeVencidos { get; } = $"Más de {Cartera.DiasDeVencimiento} días";

    public bool HayVencidos => ClientesVencidos > 0;

    public Task CargarAsync() => BuscarAsync();

    // Las demás tarjetas siguen activas mientras se leen las compras de una: si no, el siguiente toque se perdería.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ElegirAsync(TarjetaDeCliente? cliente)
    {
        if (cliente is not null)
        {
            Editor.Aviso.Ocultar();
            await Editor.MostrarAsync(cliente);
        }
    }

    async partial void OnTextoChanged(string value)
    {
        // Si durante la pausa se quitaron los filtros, lo que se había escrito ya no cuenta.
        if (!_quitandoFiltros && await _espera.EsperarAsync() && value == Texto)
        {
            await FiltrarAsync();
        }
    }

    async partial void OnSoloQueDebenChanged(bool value)
    {
        if (_cargado && !_quitandoFiltros)
        {
            await FiltrarAsync();
        }
    }

    // Quien cambia los filtros ya pasó a otra cosa: ni el aviso de lo último ni el cliente recién creado vienen al caso.
    private async Task FiltrarAsync()
    {
        Editor.Aviso.Ocultar();
        _porMostrar = null;
        await BuscarAsync();
    }

    private async Task BuscarAsync()
    {
        int turno = _turnos.Pedir();
        var resultado = await _clientes.BuscarAsync(new FiltroClientes(Texto, SoloQueDeben));
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        MostrarResultado(resultado);
        _cargado = true;
        await MostrarElNuevoAsync();
    }

    private void MostrarResultado(ResultadoDeClientes resultado)
    {
        var hoy = DateOnly.FromDateTime(_reloj.GetLocalNow().Date);
        Clientes = [.. resultado.Clientes.Select(c => TarjetaDeCliente.De(c, hoy))];
        LeDeben = FormatoMoneda.FormatearPromedio(resultado.PorCobrar);
        ClientesQueDeben = resultado.ClientesQueDeben;
        ClientesVencidos = resultado.ClientesVencidos;
        SinResultados = Clientes.Count == 0;
        MensajeVacio = !string.IsNullOrWhiteSpace(Texto) ? "No hay clientes con estos filtros."
            : SoloQueDeben ? "Nadie le debe."
            : "Todavía no hay clientes.";

        if (Editor.Cliente is { } elegido)
        {
            Editor.Refrescar(Buscar(elegido.Cliente.Id));
        }
    }

    // Un cliente nuevo no debe nada: si los filtros lo esconden, se quitan para poder mostrarlo.
    private async Task MostrarElNuevoAsync()
    {
        if (_porMostrar is not { } id)
        {
            return;
        }

        if (Buscar(id) is null && (SoloQueDeben || Texto.Length > 0))
        {
            QuitarFiltros();
            await BuscarAsync();
            return;
        }

        _porMostrar = null;
        if (Buscar(id) is { } nuevo && !Editor.EstaAbierto)
        {
            await Editor.MostrarAsync(nuevo);
        }
    }

    private void QuitarFiltros()
    {
        _quitandoFiltros = true;
        SoloQueDeben = false;
        Texto = string.Empty;
        _quitandoFiltros = false;
    }

    private TarjetaDeCliente? Buscar(Guid id) => Clientes.FirstOrDefault(c => c.Cliente.Id == id);
}
