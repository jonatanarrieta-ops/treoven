using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas.Lista;

// Los formularios del detalle: cuál está abierto y lo escrito en cada uno.
public sealed partial class FormulariosDeVentaViewModel(TimeProvider reloj) : ObservableObject
{
    [ObservableProperty]
    public partial FormularioDeVenta Abierto { get; private set; }

    public AbonoViewModel Abono { get; } = new(reloj);

    public CorreccionDeVentaViewModel Correccion { get; } = new();

    [ObservableProperty]
    public partial string MotivoAnulacion { get; set; } = string.Empty;

    // Guardar la comisión no borra lo que se estaba cambiando en los datos, ni al revés.
    public bool QuedaPorGuardar => Abierto == FormularioDeVenta.Correccion && Correccion.TieneCambios;

    // Cerrar un formulario, o abrir otro, descarta lo que tenía escrito.
    public void Alternar(FormularioDeVenta formulario, VentaDetalle venta)
    {
        Vaciar(venta);
        Abierto = Abierto == formulario ? FormularioDeVenta.Ninguno : formulario;
    }

    public void Cerrar(VentaDetalle? venta)
    {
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
