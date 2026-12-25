using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Desktop.Shell;
using Ledger.Desktop.Ventas.Lista;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Ventas.Clientes;

public sealed partial class EditorDeClienteViewModel(
    IServicioDeClientes clientes,
    IServicioDeConsultaDeVentas ventas,
    IDialogos dialogos,
    INavegador navegador,
    VentaPorAbrir ventaPorAbrir,
    TimeProvider reloj) : ObservableObject
{
    private const string DatosGuardados = "Datos del cliente guardados.";

    private readonly TurnoDeConsulta _turnosDelHistorial = new();

    // Cambia cada vez que el panel cambia de cliente. Así una acción sabe si lo que empezó sigue a la vista.
    private object _apertura = new();
    private (string Nombre, string Contacto) _sinCambios = (string.Empty, string.Empty);
    private bool _yaSeGuardo;

    // Lleva el Id del cliente recién creado, si hay que mostrarlo.
    public event EventHandler<Guid?>? Cambio;

    public Aviso Aviso { get; } = new();

    public ObservableCollection<CompraDelCliente> Historial { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayCliente), nameof(EstaAbierto), nameof(Titulo), nameof(Resumen))]
    public partial TarjetaDeCliente? Cliente { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstaAbierto), nameof(Titulo))]
    public partial bool CreandoCliente { get; private set; }

    [ObservableProperty]
    public partial string Nombre { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Contacto { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GuardarCommand), nameof(EliminarCommand))]
    private partial bool Ocupado { get; set; }

    private bool PuedeActuar => !Ocupado;

    public bool HayCliente => Cliente is not null;

    public bool EstaAbierto => HayCliente || CreandoCliente;

    public string Titulo => CreandoCliente ? "Nuevo cliente" : Cliente?.Cliente.Nombre ?? string.Empty;

    public string Resumen => Cliente?.Cliente switch
    {
        null => string.Empty,
        { Compras: 0 } => "Sin compras",
        { Compras: 1 } c => $"1 compra por {FormatoMoneda.Formatear(c.TotalComprado)}",
        var c => $"{c.Compras} compras por {FormatoMoneda.Formatear(c.TotalComprado)}",
    };

    public string? AdvertenciaAlSalir =>
        !TieneCambios ? null
        : CreandoCliente ? "El cliente nuevo no se ha guardado. Si sigue, se pierde."
        : $"Los cambios de \"{Titulo}\" no se han guardado. Si sigue, se pierden.";

    private bool TieneCambios => (Nombre, Contacto) != _sinCambios;

    public async Task MostrarAsync(TarjetaDeCliente cliente)
    {
        ArgumentNullException.ThrowIfNull(cliente);

        if (Cliente?.Cliente.Id != cliente.Cliente.Id)
        {
            Abrir(cliente, creando: false);
        }

        int turno = _turnosDelHistorial.Pedir();
        var historial = await ventas.BuscarAsync(new FiltroVentas(ClienteId: cliente.Cliente.Id));
        if (_turnosDelHistorial.EsVigente(turno))
        {
            var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().Date);
            Historial.Reemplazar(historial.Ventas.Select(v => CompraDelCliente.De(v, hoy)));
        }
    }

    // Llega nulo cuando el cliente ya no entra en los filtros.
    public void Refrescar(TarjetaDeCliente? cliente)
    {
        if (cliente is null)
        {
            if (!TieneCambios)
            {
                Cerrar();
            }

            return;
        }

        bool conservar = TieneCambios;
        Cliente = cliente;
        if (!conservar)
        {
            LlenarCampos(cliente);
        }
    }

    // Lo que se está guardando no se pierde.
    public async Task<bool> PuedeReemplazarseAsync() =>
        Ocupado
        || AdvertenciaAlSalir is not { } advertencia
        || await dialogos.ConfirmarAsync("Descartar cambios", advertencia, "Descartar");

    [RelayCommand]
    private async Task NuevoClienteAsync()
    {
        if (await PuedeReemplazarseAsync())
        {
            Aviso.Ocultar();
            Abrir(null, creando: true);
        }
    }

    [RelayCommand]
    private async Task CerrarAsync()
    {
        if (await PuedeReemplazarseAsync())
        {
            Cerrar();
        }
    }

    [RelayCommand(CanExecute = nameof(PuedeActuar))]
    private Task GuardarAsync()
    {
        if (CreandoCliente)
        {
            return CrearAsync(Nombre, Contacto);
        }

        if (Cliente?.Cliente is not { } cliente)
        {
            return Task.CompletedTask;
        }

        if (_yaSeGuardo && !TieneCambios)
        {
            Aviso.MostrarExito(DatosGuardados);
            return Task.CompletedTask;
        }

        return EditarAsync(cliente, Nombre, Contacto);
    }

    [RelayCommand(CanExecute = nameof(PuedeActuar))]
    private async Task EliminarAsync()
    {
        // Con la pregunta abierta puede cambiar el cliente que se ve.
        object apertura = _apertura;
        if (!PuedeActuar
            || Cliente?.Cliente is not { } cliente
            || !await dialogos.ConfirmarAsync("Eliminar cliente", $"¿Eliminar a \"{cliente.Nombre}\"?", "Eliminar"))
        {
            return;
        }

        await AplicarAsync(apertura, cliente.Nombre, () => clientes.EliminarAsync(cliente.Id), "Cliente eliminado.", _ =>
        {
            Cerrar();
            return null;
        });
    }

    [RelayCommand]
    private async Task AbrirVentaAsync(CompraDelCliente? compra)
    {
        if (compra is null || !await PuedeReemplazarseAsync())
        {
            return;
        }

        ventaPorAbrir.Pedir(compra.Venta.Id, compra.Venta.Numero);
        navegador.IrA(typeof(VentasPage));
    }

    private Task CrearAsync(string nombre, string contacto) => AplicarAsync(
        _apertura,
        nombre.Trim(),
        () => clientes.CrearAsync(nombre, contacto),
        "Cliente creado.",
        creado =>
        {
            Cerrar();
            return creado.Valor;
        });

    // Es lo que se envió, no lo que se ve. Mientras se guardaba pudo escribirse algo más.
    private Task EditarAsync(ClienteConSaldo cliente, string nombre, string contacto) => AplicarAsync(
        _apertura,
        cliente.Nombre,
        () => clientes.EditarAsync(cliente.Id, nombre, contacto),
        DatosGuardados,
        _ =>
        {
            _sinCambios = (nombre, contacto);
            _yaSeGuardo = true;
            return null;
        });

    // Se da por guardado antes de refrescar la lista, para que no se pueda repetir si esa lectura falla.
    private async Task AplicarAsync<T>(
        object apertura, string nombre, Func<Task<T>> accion, string exito, Func<T, Guid?> alGuardar)
        where T : Resultado
    {
        if (!PuedeActuar)
        {
            return;
        }

        Guid? porMostrar = null;
        Aviso.Ocultar();
        Ocupado = true;
        try
        {
            var resultado = await accion();

            bool sigueALaVista = apertura == _apertura;
            string deQuien = sigueALaVista ? string.Empty : $"{nombre}: ";
            if (!resultado.EsExitoso)
            {
                Aviso.MostrarError(deQuien + resultado.Error);
                return;
            }

            if (sigueALaVista)
            {
                porMostrar = alGuardar(resultado);
            }

            Aviso.MostrarExito(deQuien + exito);
        }
        finally
        {
            Ocupado = false;
        }

        Cambio?.Invoke(this, porMostrar);
    }

    private void Cerrar() => Abrir(null, creando: false);

    private void Abrir(TarjetaDeCliente? cliente, bool creando)
    {
        _apertura = new object();
        _turnosDelHistorial.Pedir();
        _yaSeGuardo = false;
        Historial.Clear();
        LlenarCampos(cliente);
        Cliente = cliente;
        CreandoCliente = creando;
    }

    private void LlenarCampos(TarjetaDeCliente? cliente)
    {
        Nombre = cliente?.Cliente.Nombre ?? string.Empty;
        Contacto = cliente?.Cliente.Contacto ?? string.Empty;
        _sinCambios = (Nombre, Contacto);
    }
}
