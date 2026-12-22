using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Desktop.Shell;
using Ledger.Desktop.Ventas.Lista;

namespace Ledger.Desktop.Ventas;

// Cartera por cliente (RF-CRE-05) y clientes guardados (RF-CRE-06).
public sealed partial class ClientesViewModel(
    IServicioDeClientes clientes,
    IServicioDeConsultaDeVentas ventas,
    IDialogos dialogos,
    INavegador navegador,
    VentaPorAbrir ventaPorAbrir) : ObservableObject
{
    private readonly EsperaAlEscribir _espera = new();
    private readonly TurnoDeConsulta _turnos = new();
    private readonly TurnoDeConsulta _turnosDelHistorial = new();
    private bool _cargado;
    private readonly RecargaDeLista _recarga = new();

    public Aviso Aviso { get; } = new();

    public ObservableCollection<ClienteConSaldo> Clientes { get; } = [];

    public ObservableCollection<VentaResumen> Historial { get; } = [];

    [ObservableProperty]
    public partial string Texto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool SoloQueDeben { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayCliente), nameof(MuestraFormulario), nameof(TituloFormulario), nameof(Resumen))]
    public partial ClienteConSaldo? ClienteSeleccionado { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MuestraFormulario), nameof(TituloFormulario))]
    public partial bool CreandoCliente { get; set; }

    [ObservableProperty]
    public partial string Nombre { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Contacto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PorCobrar { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ClientesQueDeben { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool SinResultados { get; set; }

    public bool HayCliente => ClienteSeleccionado is not null;

    public bool MuestraFormulario => HayCliente || CreandoCliente;

    public string TituloFormulario => CreandoCliente ? "Nuevo cliente" : ClienteSeleccionado?.Nombre ?? string.Empty;

    public string Resumen => ClienteSeleccionado switch
    {
        null => string.Empty,
        { Compras: 0 } => "Sin compras",
        { Compras: 1 } c => $"1 compra por {FormatoMoneda.Formatear(c.TotalComprado)}",
        var c => $"{c.Compras} compras por {FormatoMoneda.Formatear(c.TotalComprado)}",
    };

    public string Debe => FormatoMoneda.Formatear(ClienteSeleccionado?.Deuda?.Saldo ?? 0m);

    public bool TieneDeuda => ClienteSeleccionado?.Deuda is not null;

    public async Task CargarAsync() => await BuscarAsync();

    async partial void OnTextoChanged(string value)
    {
        if (await _espera.EsperarAsync())
        {
            await BuscarAsync();
        }
    }

    async partial void OnSoloQueDebenChanged(bool value)
    {
        if (_cargado)
        {
            await BuscarAsync();
        }
    }

    async partial void OnClienteSeleccionadoChanged(ClienteConSaldo? value)
    {
        OnPropertyChanged(nameof(Debe));
        OnPropertyChanged(nameof(TieneDeuda));

        // Al refrescar la lista se vuelve a elegir el mismo cliente: no se pisa lo que se está escribiendo.
        if (!_recarga.EnCurso)
        {
            await MostrarClienteAsync(value);
        }
    }

    [RelayCommand]
    private void NuevoCliente()
    {
        ClienteSeleccionado = null;
        CreandoCliente = true;
        Nombre = string.Empty;
        Contacto = string.Empty;
        Aviso.Ocultar();
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (CreandoCliente)
        {
            var creado = await clientes.CrearAsync(Nombre, Contacto);
            if (!creado.EsExitoso)
            {
                Aviso.MostrarError(creado.Error!);
                return;
            }

            await RefrescarYElegirAsync(creado.Valor, "Cliente creado.");
            return;
        }

        if (ClienteSeleccionado is not { } cliente)
        {
            return;
        }

        var resultado = await clientes.EditarAsync(cliente.Id, Nombre, Contacto);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        await RefrescarYElegirAsync(cliente.Id, "Datos del cliente guardados.");
    }

    [RelayCommand]
    private async Task EliminarAsync()
    {
        if (ClienteSeleccionado is not { } cliente
            || !await dialogos.ConfirmarAsync("Eliminar cliente", $"¿Eliminar a \"{cliente.Nombre}\"?", "Eliminar"))
        {
            return;
        }

        var resultado = await clientes.EliminarAsync(cliente.Id);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        ClienteSeleccionado = null;
        await BuscarAsync();
    }

    [RelayCommand]
    private void AbrirVenta(VentaResumen? venta)
    {
        if (venta is null)
        {
            return;
        }

        ventaPorAbrir.Pedir(venta.Id, venta.Numero);
        navegador.IrA(typeof(VentasPage));
    }

    private async Task RefrescarYElegirAsync(Guid id, string exito)
    {
        CreandoCliente = false;
        await BuscarAsync();

        // Un cliente nuevo no debe nada: si el filtro lo esconde, se quita para poder mostrarlo.
        if (Clientes.All(c => c.Id != id) && SoloQueDeben)
        {
            _cargado = false;
            SoloQueDeben = false;
            await BuscarAsync();
        }

        var elegido = Clientes.FirstOrDefault(c => c.Id == id);
        if (ClienteSeleccionado == elegido)
        {
            await MostrarClienteAsync(elegido);
        }
        else
        {
            ClienteSeleccionado = elegido;
        }

        Aviso.MostrarExito(exito);
    }

    private async Task MostrarClienteAsync(ClienteConSaldo? cliente)
    {
        Aviso.Ocultar();
        Historial.Clear();
        int turno = _turnosDelHistorial.Pedir();
        if (cliente is null)
        {
            return;
        }

        CreandoCliente = false;
        Nombre = cliente.Nombre;
        Contacto = cliente.Contacto ?? string.Empty;
        var historial = await ventas.BuscarAsync(new FiltroVentas(ClienteId: cliente.Id));
        if (_turnosDelHistorial.EsVigente(turno))
        {
            Historial.Reemplazar(historial.Ventas);
        }
    }

    private async Task BuscarAsync()
    {
        int turno = _turnos.Pedir();
        var resultado = await clientes.BuscarAsync(new FiltroClientes(Texto, SoloQueDeben));
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        await MostrarClientesAsync(resultado.Clientes);
        PorCobrar = FormatoMoneda.Formatear(resultado.PorCobrar);
        ClientesQueDeben = resultado.ClientesQueDeben switch
        {
            0 => "Nadie debe",
            1 => "1 cliente debe",
            int n => $"{n} clientes deben",
        };
        SinResultados = Clientes.Count == 0;
        _cargado = true;
    }

    private async Task MostrarClientesAsync(IReadOnlyList<ClienteConSaldo> encontrados)
    {
        Guid? elegido = ClienteSeleccionado?.Id;
        _recarga.Hacer(() =>
        {
            Clientes.Reemplazar(encontrados);
            if (!CreandoCliente)
            {
                ClienteSeleccionado = Clientes.FirstOrDefault(c => c.Id == elegido);
            }
        });

        // El cliente elegido ya no entra en el filtro: se cierra su ficha.
        if (elegido is not null && ClienteSeleccionado is null && !CreandoCliente)
        {
            await MostrarClienteAsync(null);
        }
    }
}
