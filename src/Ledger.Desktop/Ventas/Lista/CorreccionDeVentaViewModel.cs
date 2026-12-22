using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Desktop.Ventas.Vender;
using Ledger.Domain.Common;
using Ledger.Domain.Ventas;

namespace Ledger.Desktop.Ventas.Lista;

public sealed record ComisionEscrita(bool Aplicar, string Porcentaje);

// Lo que se puede corregir de una venta ya hecha. Los datos y la comisión se guardan por separado.
public sealed partial class CorreccionDeVentaViewModel : ClienteDeLaVentaViewModel
{
    private DatosDeVentaEditados _datosGuardados = new(null, null, Guid.Empty, null, null);
    private ComisionEscrita _comisionGuardada = new(false, string.Empty);
    private bool _fechaNoEntendida;

    public ObservableCollection<CanalResumen> Canales { get; } = [];

    public ObservableCollection<OpcionDeLista> MetodosPago { get; } = [];

    [ObservableProperty]
    public partial bool EsCredito { get; private set; }

    [ObservableProperty]
    public partial CanalResumen? Canal { get; set; }

    // Nulo: el que tenía ya no se usa en el negocio, y se conserva mientras no se elija otro.
    [ObservableProperty]
    public partial OpcionDeLista? MetodoContado { get; set; }

    [ObservableProperty]
    public partial DateTime? FechaAcordada { get; set; }

    [ObservableProperty]
    public partial bool AplicarComision { get; set; }

    [ObservableProperty]
    public partial string Comision { get; set; } = string.Empty;

    public ComisionEscrita ComisionEnPantalla => new(AplicarComision, Comision);

    public bool TieneCambios => CambiaronLosDatos() || ComisionEnPantalla != _comisionGuardada;

    // Las listas de la pantalla sueltan lo elegido al vaciarse: por eso se guarda antes y se repone después.
    public void MostrarOpciones(OpcionesDeVenta opciones)
    {
        ArgumentNullException.ThrowIfNull(opciones);

        var canal = Canal?.Id;
        var metodo = MetodoContado?.Id;
        Canales.Reemplazar(opciones.Canales);
        MetodosPago.Reemplazar(opciones.MetodosPago);

        // Que a su cliente le cambien el nombre no es corregir la venta.
        bool esElDeLaVenta = Cliente == _datosGuardados.Cliente;
        ReemplazarClientes(opciones.Clientes);
        if (esElDeLaVenta)
        {
            _datosGuardados = _datosGuardados with { Cliente = Cliente };
        }

        ElegirCanalYMetodo(canal, metodo);
    }

    public void Empezar(VentaDetalle venta)
    {
        ArgumentNullException.ThrowIfNull(venta);

        EsCredito = venta.Condicion == CondicionDePago.Credito;
        EmpezarConCliente(venta.Cliente ?? string.Empty);
        ElegirCanalYMetodo(venta.CanalId, venta.Pagos.FirstOrDefault(p => !p.Anulado)?.MetodoId);
        FechaAcordada = venta.FechaAcordada?.ToDateTime(TimeOnly.MinValue);
        _fechaNoEntendida = false;
        AplicarComision = venta.PorcentajeComision > 0;
        Comision = AplicarComision ? venta.PorcentajeComision.ToString("0.##", CultureInfo.CurrentCulture) : string.Empty;
        _datosGuardados = Datos();
        AnotarComisionGuardada(ComisionEnPantalla);
    }

    // Lo que se envió, no lo que se ve: mientras se guardaba pudo escribirse algo más.
    public void AnotarDatosGuardados(DatosDeVentaEditados enviados)
    {
        ArgumentNullException.ThrowIfNull(enviados);
        _datosGuardados = enviados;
        AnotarContactoGuardado(enviados.Cliente, enviados.Contacto);
    }

    public void AnotarComisionGuardada(ComisionEscrita enviada) => _comisionGuardada = enviada;

    // El campo de fecha descarta lo que no entiende y vuelve a la anterior: sin esto se guardaría una que nadie escribió.
    public void AvisarFechaNoEntendida() => _fechaNoEntendida = true;

    public Resultado<DatosDeVentaEditados> ArmarDatos()
    {
        if (Canal is null)
        {
            return Resultado.Fallo<DatosDeVentaEditados>("Elija el canal de venta.");
        }

        if (EsCredito && _fechaNoEntendida)
        {
            _fechaNoEntendida = false;
            return Resultado.Fallo<DatosDeVentaEditados>(CobroViewModel.FechaNoEntendida);
        }

        return Resultado.Exito(Datos());
    }

    // Nula: sin comisión.
    public Resultado<decimal?> ArmarComision()
    {
        if (!AplicarComision)
        {
            return Resultado.Exito<decimal?>(null);
        }

        return FormatoPorcentaje.TryInterpretar(Comision, out decimal porcentaje)
            ? Resultado.Exito<decimal?>(porcentaje)
            : Resultado.Fallo<decimal?>("Escriba el porcentaje de la comisión, por ejemplo 10 o 7,5.");
    }

    partial void OnFechaAcordadaChanged(DateTime? value) => _fechaNoEntendida = false;

    private DatosDeVentaEditados Datos() => new(
        Cliente,
        Contacto,
        Canal?.Id ?? Guid.Empty,
        EsCredito ? null : MetodoContado?.Id,
        EsCredito && FechaAcordada is { } fecha ? DateOnly.FromDateTime(fecha) : null,
        PideBorrarContacto);

    // El contacto que propone el programa no lo cambió nadie.
    private bool CambiaronLosDatos()
    {
        var datos = Datos();
        return datos with
        {
            Contacto = CambioElContacto ? datos.Contacto : _datosGuardados.Contacto,
            BorrarContacto = _datosGuardados.BorrarContacto,
        } != _datosGuardados;
    }

    private void ElegirCanalYMetodo(Guid? canal, Guid? metodo)
    {
        Canal = Canales.FirstOrDefault(c => c.Id == canal);
        MetodoContado = MetodosPago.FirstOrDefault(m => m.Id == metodo);
    }
}
