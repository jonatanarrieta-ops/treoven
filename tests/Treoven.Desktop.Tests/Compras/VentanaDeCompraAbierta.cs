using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Treoven.Desktop.Compras;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Tests.Ventas.Lista;
using static Treoven.Desktop.Tests.Dobles.ArbolVisual;
using ProductosFalsos = Treoven.Desktop.Tests.Ventas.Vender.ProductosFalsos;

namespace Treoven.Desktop.Tests.Compras;

public enum FormaDeCerrar
{
    Cancelar,
    Esc,
    Equis,
}

internal sealed class VentanaDeCompraAbierta
{
    public VentanaDeCompraAbierta(double ancho = 900, double alto = 600, Action<ProductosFalsos>? preparar = null)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var productos = new ProductosFalsos();
        preparar?.Invoke(productos);
        Vm = new NuevaCompraViewModel(Servicio, productos, new ImagenesFalsas(), TimeProvider.System) { Proveedor = "Temu" };
        Ventana = new VentanaNuevaCompra(Vm, Dialogos) { Width = ancho, MinHeight = alto, Height = alto };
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

    public TextBox Campo(int linea, string nombre) =>
        Descendientes<TextBox>(Con<ItemsControl>("Lineas")).Where(t => t.Name == nombre).ElementAt(linea);

    public static void Presionar(Key tecla)
    {
        Teclado.Presionar(tecla);
        AplicacionDePrueba.Esperar();
    }
}
