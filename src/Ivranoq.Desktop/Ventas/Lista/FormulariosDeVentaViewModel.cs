using CommunityToolkit.Mvvm.ComponentModel;
using Ivranoq.Application.Ventas;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Ventas.Recibos;

namespace Ivranoq.Desktop.Ventas.Lista;

public sealed partial class FormulariosDeVentaViewModel(ReciboViewModel recibo, TimeProvider reloj) : ObservableObject
{
    private Guid? _pagoDelRecibo;

    [ObservableProperty]
    public partial FormularioDeVenta Abierto { get; private set; }

    public ReciboViewModel Recibo { get; } = recibo;

    public AbonoViewModel Abono { get; } = new(reloj);

    public CorreccionDeVentaViewModel Correccion { get; } = new();

    [ObservableProperty]
    public partial string MotivoAnulacion { get; set; } = string.Empty;

    public bool QuedaPorGuardar => Abierto == FormularioDeVenta.Correccion && Correccion.TieneCambios;

    public void Alternar(FormularioDeVenta formulario, VentaDetalle venta)
    {
        Recibo.Olvidar();
        Vaciar(venta);
        Abierto = Abierto == formulario ? FormularioDeVenta.Ninguno : formulario;
    }

    // Con pagoId nulo es el recibo de la venta.
    public Task AlternarReciboAsync(VentaDetalle venta, Guid? pagoId)
    {
        bool yaSeVe = Abierto == FormularioDeVenta.Recibo && _pagoDelRecibo == pagoId;
        Cerrar(venta);
        if (yaSeVe)
        {
            return Task.CompletedTask;
        }

        _pagoDelRecibo = pagoId;
        Abierto = FormularioDeVenta.Recibo;
        var textos = TextosDeRecibo.De(venta, pagoId, DateOnly.FromDateTime(reloj.GetLocalNow().Date));
        return Recibo.MostrarAsync(venta.Id, pagoId, textos.Titulo, textos.Detalle);
    }

    // Mientras se guardaba el abono se pudo empezar otro formulario, y el recibo no lo reemplaza.
    public Task MostrarAbonoAsync(VentaDetalle venta, Guid pagoId) =>
        Abierto == FormularioDeVenta.Ninguno && venta.Pagos.Any(p => p.Id == pagoId)
            ? AlternarReciboAsync(venta, pagoId)
            : Task.CompletedTask;

    public void Cerrar(VentaDetalle? venta)
    {
        Recibo.Olvidar();
        Abierto = FormularioDeVenta.Ninguno;
        if (venta is not null)
        {
            Vaciar(venta);
        }
    }

    public void MostrarOpciones(OpcionesDeVenta opciones)
    {
        ArgumentNullException.ThrowIfNull(opciones);

        Abono.MetodosPago.Reemplazar(opciones.MetodosPago);
        Correccion.MostrarOpciones(opciones);
    }

    private void Vaciar(VentaDetalle venta)
    {
        Abono.Vaciar();
        MotivoAnulacion = string.Empty;
        Correccion.Empezar(venta);
    }
}
