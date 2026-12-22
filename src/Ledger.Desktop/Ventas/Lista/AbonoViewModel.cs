using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Ventas.Lista;

// Con qué y cuándo pagó. Al saldar, el monto lo pone el servicio.
public sealed record FormaDePago(Guid Metodo, DateOnly Fecha);

public sealed record AbonoEscrito(decimal Monto, FormaDePago Pago);

// Lo que se escribe para registrar un abono o saldar la venta.
public sealed partial class AbonoViewModel(TimeProvider reloj) : ObservableObject
{
    public const string FechaNoEntendida =
        "La fecha del abono no se entendió. Escríbala como 15/01/2027 o elíjala en el calendario.";

    private bool _fechaNoEntendida;

    public ObservableCollection<OpcionDeLista> MetodosPago { get; } = [];

    [ObservableProperty]
    public partial string Monto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial OpcionDeLista? Metodo { get; set; }

    [ObservableProperty]
    public partial DateTime? Fecha { get; set; }

    // El campo de fecha descarta lo que no entiende y vuelve a la anterior: sin esto el abono quedaría con otra fecha.
    public void AvisarFechaNoEntendida() => _fechaNoEntendida = true;

    public Resultado<AbonoEscrito> Armar()
    {
        if (!FormatoMoneda.TryInterpretar(Monto, out decimal monto) || monto <= 0)
        {
            return Resultado.Fallo<AbonoEscrito>("Escriba cuánto abonó, por ejemplo 20.000.");
        }

        var pago = ArmarPago();
        return pago.EsExitoso
            ? Resultado.Exito(new AbonoEscrito(monto, pago.Valor))
            : Resultado.Fallo<AbonoEscrito>(pago.Error!);
    }

    public Resultado<FormaDePago> ArmarPago()
    {
        if (_fechaNoEntendida)
        {
            _fechaNoEntendida = false;
            return Resultado.Fallo<FormaDePago>(FechaNoEntendida);
        }

        return Metodo is { } metodo && Fecha is DateTime fecha
            ? Resultado.Exito(new FormaDePago(metodo.Id, DateOnly.FromDateTime(fecha)))
            : Resultado.Fallo<FormaDePago>("Elija el método de pago y la fecha del abono.");
    }

    public void Vaciar()
    {
        Monto = string.Empty;
        Metodo = MetodosPago.FirstOrDefault();
        Fecha = reloj.GetLocalNow().Date;
        _fechaNoEntendida = false;
    }

    partial void OnFechaChanged(DateTime? value) => _fechaNoEntendida = false;
}
