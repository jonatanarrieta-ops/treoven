using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Desktop.Ventas.Recibos;

namespace Ledger.Desktop.Ventas.Lista;

// Los formularios del detalle: cuál está abierto y lo escrito en cada uno.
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

    // Guardar la comisión no borra lo que se estaba cambiando en los datos, ni al revés.
    public bool QuedaPorGuardar => Abierto == FormularioDeVenta.Correccion && Correccion.TieneCambios;

    // Cerrar un formulario, o abrir otro, descarta lo que tenía escrito.
    public void Alternar(FormularioDeVenta formulario, VentaDetalle venta)
    {
        Recibo.Olvidar();
        Vaciar(venta);
        Abierto = Abierto == formulario ? FormularioDeVenta.Ninguno : formulario;
    }

    // Pago nulo: el recibo de la venta. Pedir el que ya se ve lo cierra, como los demás.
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

    // El del último abono anotado. Si mientras se guardaba se abrió otro formulario, no se lo quita.
    public Task MostrarElUltimoAbonoAsync(VentaDetalle venta)
    {
        ArgumentNullException.ThrowIfNull(venta);

        var ultimo = venta.Pagos.Where(p => !p.EsDeLaVenta(venta)).MaxBy(p => p.Registrado);
        return ultimo is null || Abierto != FormularioDeVenta.Ninguno
            ? Task.CompletedTask
            : AlternarReciboAsync(venta, ultimo.Id);
    }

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
