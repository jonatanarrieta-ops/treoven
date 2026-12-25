using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ledger.Desktop.Ajustes;
using Ledger.Desktop.Asistente;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Common;
using Ledger.Desktop.Compras;
using Ledger.Desktop.Productos;
using Ledger.Desktop.Seguridad;
using Ledger.Desktop.Shell;
using Ledger.Desktop.Tests.Caja;
using Ledger.Desktop.Tests.Compras;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Vender;
using Ledger.Domain.Common;
using Microsoft.Extensions.Logging.Abstractions;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using Button = System.Windows.Controls.Button;
using EnVender = Ledger.Desktop.Tests.Ventas.Vender;
using PasswordBox = Wpf.Ui.Controls.PasswordBox;
using TextBox = Wpf.Ui.Controls.TextBox;

namespace Ledger.Desktop.Tests.Accesibilidad;

[Collection(nameof(AplicacionDePrueba))]
public sealed class NombresEnLasVentanasTests(AplicacionDePrueba aplicacion)
{
    private static readonly Dictionary<Type, Func<(Window Ventana, Action[] Cambios)>> Ventanas = new()
    {
        [typeof(MainWindow)] = Principal,
        [typeof(VentanaAcceso)] = Acceso,
        [typeof(VentanaAsistente)] = Asistente,
        [typeof(VentanaProducto)] = Producto,
        [typeof(VentanaNuevaCompra)] = NuevaCompra,
        [typeof(VentanaMoverPlata)] = MoverPlata,
        [typeof(VentanaCerrarCaja)] = CerrarCaja,
        [typeof(VentanaAbrirAntesDeCobrar)] = AbrirAntesDeCobrar,
        [typeof(VentanaImagen)] = Imagen,
    };

    public static TheoryData<Type> Todas => [.. typeof(App).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Window)))];

    [Theory]
    [MemberData(nameof(Todas))]
    public void NingunControl_DiceElNombreDeUnaClase(Type tipo) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var (ventana, cambios) = Ventanas[tipo]();
        Revisar(ventana, cambios);
    });

    [Fact]
    public void LosDialogosConUnCampo_DicenQueSePide() => aplicacion.Ejecutar(() =>
    {
        var texto = new TextBox();
        Revisar(
            Dialogos.CrearConCampo("Nueva categoría", "Escriba el nombre de la categoría.", "Crear", texto),
            () => Escribir(texto, () => texto.Text = "Bebidas"));

        var contrasena = new PasswordBox();
        Revisar(
            Dialogos.CrearConCampo("Confirme con su contraseña", "Por seguridad, escríbala.", "Restaurar", contrasena),
            () => Escribir(contrasena, () => contrasena.Password = "Nueva-1234"));
    });

    // El botón de borrar solo aparece con el foco en el campo y algo escrito.
    private static void Escribir(TextBox campo, Action escribir)
    {
        campo.Focus().ShouldBeTrue();
        escribir();
        AplicacionDePrueba.Esperar();
        Descendientes<Button>(campo).Single(b => b.Name == "ClearButton").IsVisible.ShouldBeTrue();
    }

    private static void Revisar(Window ventana, params Action[] cambios)
    {
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            NombresParaElLector.Revisar(ventana, cambios);
        }
        finally
        {
            ventana.Close();
            AplicacionDePrueba.Esperar();
        }
    }

    private static MarcaDelNegocio Marca() =>
        new(new ConfiguracionFalsa(), new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance);

    private static (Window, Action[]) Principal()
    {
        var vender = new VenderViewModel(
            new EnVender.VentasFalsas(), new EnVender.ProductosFalsos(), new EnVender.ImagenesFalsas(), new VentanasDeCajaFalsas(),
            new RecibosFalsos().ViewModel(), new RegistroFalso<VenderViewModel>());
        var bloqueo = new BloqueoDelPrograma();
        var ventana = new MainWindow(
            new MainWindowViewModel(Marca(), new DialogosFalsos()), new PaginasVacias(), new DialogosFalsos(), vender, bloqueo);
        return (ventana, [() => bloqueo.Activar("Restaurando el respaldo…"), bloqueo.Quitar]);
    }

    private static (Window, Action[]) Acceso()
    {
        var vm = new VentanaAccesoViewModel(new AccesoFalso());
        return (new VentanaAcceso(vm, new DialogosFalsos()),
        [
            () => vm.OlvideContrasenaCommand.Execute(null),
            () =>
            {
                vm.CodigoEscrito = AccesoFalso.CodigoAnterior;
                vm.RecuperarCommand.Execute(null);
            },
        ]);
    }

    private static (Window, Action[]) Asistente()
    {
        var marca = Marca();
        var vm = new AsistenteViewModel(
            new AccesoFalso { AlConfigurar = (_, _, _) => Task.FromResult(Resultado.Exito(AccesoFalso.CodigoGenerado)) },
            new AsistenteFalso(), marca, new LogoViewModel(marca, new DialogosFalsos()), new ColoresViewModel(marca), new DatosDelReciboViewModel())
        {
            NombreNegocio = "Moda Urbana",
        };

        // Un cambio por paso, del nombre del negocio al recibo.
        return (new VentanaAsistente(vm, new DialogosFalsos()),
        [
            () => Llegar(PasoDelAsistente.Contrasena),
            () => Llegar(PasoDelAsistente.Codigo),
            () =>
            {
                vm.CodigoAnotado = true;
                Llegar(PasoDelAsistente.Identidad);
            },
            () => Llegar(PasoDelAsistente.TipoDeTienda),
            () =>
            {
                vm.TiendaElegida = vm.Tiendas[0];
                Llegar(PasoDelAsistente.Recibo);
            },
        ]);

        void Llegar(PasoDelAsistente paso)
        {
            vm.ContinuarCommand.Execute(null);
            vm.Paso.ShouldBe(paso);
        }
    }

    private static (Window, Action[]) Producto()
    {
        var vm = new ProductoViewModel(new EnVender.ProductosFalsos(), new EnVender.ImagenesFalsas(), new DialogosFalsos());
        vm.CargarAsync(null).IsCompletedSuccessfully.ShouldBeTrue();
        return (new VentanaProducto(vm, new DialogosFalsos()),
            [() => vm.CargarAsync(EnVender.ProductosFalsos.Termo).IsCompletedSuccessfully.ShouldBeTrue()]);
    }

    private static (Window, Action[]) NuevaCompra()
    {
        var abierta = new VentanaDeCompraAbierta();
        abierta.Dialogos.Confirmar = true;
        abierta.Vm.CargarAsync().IsCompletedSuccessfully.ShouldBeTrue();
        return (abierta.Ventana, [() => abierta.Vm.Texto = "l", () => abierta.Vm.AgregarPrimeroCommand.Execute(null)]);
    }

    private static (Window, Action[]) MoverPlata()
    {
        var vm = new MoverPlataViewModel(new CajaFalsa { Estado = CajaDePrueba.Abierta() });
        vm.CargarAsync(430_000m).IsCompletedSuccessfully.ShouldBeTrue();
        return (new VentanaMoverPlata(vm), []);
    }

    private static (Window, Action[]) CerrarCaja()
    {
        var servicio = new CajaFalsa { Estado = CajaDePrueba.Abierta() };
        var vm = new CerrarCajaViewModel(servicio, new RelojConCronometro());
        vm.Mostrar(servicio.Estado.DeHoy!, servicio.Estado);
        return (new VentanaCerrarCaja(vm, new DialogosFalsos()), [() => vm.Billetes[0].Cantidad = "1"]);
    }

    private static (Window, Action[]) AbrirAntesDeCobrar()
    {
        var vm = new AbrirAntesDeCobrarViewModel(
            new CajaFalsa { Estado = CajaDePrueba.SinAbrir() }, NullLogger<AbrirAntesDeCobrarViewModel>.Instance);
        vm.PreguntarAsync(() => Task.FromResult(true), () => { }).IsCompletedSuccessfully.ShouldBeTrue();
        return (new VentanaAbrirAntesDeCobrar(vm), []);
    }

    // Su constructor es privado porque el programa solo la abre como diálogo, con una foto del disco.
    private static (Window, Action[]) Imagen()
    {
        var foto = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, palette: null, new byte[4], stride: 4);
        var ventana = (Window)Activator.CreateInstance(
            typeof(VentanaImagen), BindingFlags.Instance | BindingFlags.NonPublic, binder: null, [foto, "Bota"], culture: null)!;
        return (ventana, []);
    }

    private sealed class PaginasVacias : IServiceProvider
    {
        public object GetService(Type serviceType) => new System.Windows.Controls.Page();
    }
}
