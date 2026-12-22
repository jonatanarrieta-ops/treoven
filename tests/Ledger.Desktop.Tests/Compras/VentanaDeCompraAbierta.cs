using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Desktop.Compras;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Lista;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using ProductosFalsos = Ledger.Desktop.Tests.Ventas.Vender.ProductosFalsos;

namespace Ledger.Desktop.Tests.Compras;

public enum FormaDeCerrar
{
    Cancelar,
    Esc,
    Equis,
}

// "Nueva compra" abierta, con lo que hace quien la usa.
internal sealed class VentanaDeCompraAbierta
{
    public VentanaDeCompraAbierta(double ancho = 900, double alto = 600, Action<ProductosFalsos>? preparar = null)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var productos = new ProductosFalsos();
        preparar?.Invoke(productos);
        Vm = new NuevaCompraViewModel(Servicio, productos, new ImagenesFalsas(), TimeProvider.System) { Proveedor = "Temu" };
        Ventana = new VentanaNuevaCompra(Vm, Dialogos) { Width = ancho, Height = alto };
    }

    public ComprasFalsas Servicio { get; } = new();

    public DialogosFalsos Dialogos { get; } = new() { Confirmar = false };

    public NuevaCompraViewModel Vm { get; }

    public VentanaNuevaCompra Ventana { get; }

    public TextBox Buscador => Con<TextBox>("Buscador");

    public static void Abrir(
        AplicacionDePrueba aplicacion,
        Action<VentanaDeCompraAbierta> prueba,
        double ancho = 900,
        double alto = 600,
        Action<ProductosFalsos>? preparar = null) => aplicacion.Ejecutar(() =>
    {
        var abierta = new VentanaDeCompraAbierta(ancho, alto, preparar);
        abierta.Vm.CargarAsync().IsCompletedSuccessfully.ShouldBeTrue();
        AplicacionDePrueba.Mostrar(abierta.Ventana);
        try
        {
            prueba(abierta);
        }
        finally
        {
            abierta.Dialogos.Confirmar = true;
            abierta.Ventana.Close();
            AplicacionDePrueba.Esperar();
        }
    });

    public T Con<T>(string nombre)
        where T : FrameworkElement => Descendientes<T>(Ventana).Single(e => e.Name == nombre);

    public void Agregar(string texto)
    {
        Buscador.Focus();
        Buscador.Text = texto;
        Presionar(Key.Enter);
    }

    public void Cerrar(FormaDeCerrar forma)
    {
        switch (forma)
        {
            case FormaDeCerrar.Cancelar:
                Con<Button>("Cancelar").Focus().ShouldBeTrue();
                Presionar(Key.Enter);
                break;
            case FormaDeCerrar.Esc:
                Presionar(Key.Escape);
                break;
            default:
                Ventana.Close();
                AplicacionDePrueba.Esperar();
                break;
        }
    }

    // El campo de esa línea, en el orden en que se agregaron.
    public TextBox Campo(int linea, string nombre) =>
        Descendientes<TextBox>(Con<ItemsControl>("Lineas")).Where(t => t.Name == nombre).ElementAt(linea);

    public static void Presionar(Key tecla)
    {
        // Se suelta primero: la que cerró la ventana de la prueba anterior contaría como dejada presionada.
        Teclado.Soltar(tecla);
        Teclado.Presionar(tecla);
        AplicacionDePrueba.Esperar();
    }
}
