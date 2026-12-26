using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Navigation;
using Treoven.Application.Caja;
using Treoven.Desktop.Ajustes;
using Treoven.Desktop.Balance;
using Treoven.Desktop.Caja;
using Treoven.Desktop.Common;
using Treoven.Desktop.Compras;
using Treoven.Desktop.Gastos;
using Treoven.Desktop.Inicio;
using Treoven.Desktop.Inventario;
using Treoven.Desktop.Productos;
using Treoven.Desktop.Respaldos;
using Treoven.Desktop.Shell;
using Treoven.Desktop.Tests.Balance;
using Treoven.Desktop.Tests.Caja;
using Treoven.Desktop.Tests.Compras;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Tests.Gastos;
using Treoven.Desktop.Tests.Inicio;
using Treoven.Desktop.Tests.Inventario;
using Treoven.Desktop.Tests.Productos;
using Treoven.Desktop.Tests.Ventas.Clientes;
using Treoven.Desktop.Tests.Ventas.Lista;
using Treoven.Desktop.Ventas;
using Treoven.Desktop.Ventas.Clientes;
using Treoven.Desktop.Ventas.Lista;
using Treoven.Desktop.Ventas.Vender;
using Treoven.Domain.Inventario;
using Microsoft.Extensions.Logging.Abstractions;
using static Treoven.Desktop.Tests.Dobles.TamanoDePagina;
using EnVender = Treoven.Desktop.Tests.Ventas.Vender;

namespace Treoven.Desktop.Tests.Accesibilidad;

[Collection(nameof(AplicacionDePrueba))]
public sealed class NombresEnLasPaginasTests(AplicacionDePrueba aplicacion)
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5));

    private static readonly Dictionary<Type, Func<(Page Pagina, Action[] Cambios)>> Paginas = new()
    {
        [typeof(InicioPage)] = Inicio,
        [typeof(VenderPage)] = Vender,
        [typeof(VentasPage)] = Ventas,
        [typeof(ClientesPage)] = Clientes,
        [typeof(ProductosPage)] = Productos,
        [typeof(KardexPage)] = Kardex,
        [typeof(ComprasPage)] = Compras,
        [typeof(GastosPage)] = Gastos,
        [typeof(CajaPage)] = Caja,
        [typeof(DiasDeCajaPage)] = DiasDeCaja,
        [typeof(BalancePage)] = Balance,
        [typeof(AjustesPage)] = Ajustes,
    };

    // Las que tienen XAML propio: PaginaDeCaja es solo la base de dos de ellas.
    public static TheoryData<Type> Todas =>
        [.. typeof(App).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Page)) && t.IsAssignableTo(typeof(IComponentConnector)))];

    [Theory]
    [MemberData(nameof(Todas))]
    public void NingunControl_DiceElNombreDeUnaClase(Type tipo) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var (pagina, cambios) = Paginas[tipo]();
        var marco = new Frame { NavigationUIVisibility = NavigationUIVisibility.Hidden, Width = AnchoGrande, Height = AltoGrande };
        var ventana = new Window { Title = "Ivranoq", Content = marco, Width = AnchoGrande + 40, Height = AltoGrande + 60 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            marco.Navigate(pagina);
            AplicacionDePrueba.Esperar();
            NombresParaElLector.Revisar(ventana, cambios);
        }
        finally
        {
            ventana.Close();
        }
    });

    private static (Page, Action[]) Inicio()
    {
        var caja = new CajaFalsa { Estado = CajaDePrueba.SinAbrir() };
        var vm = new InicioViewModel(
            new InicioFalso(), caja, new ConfiguracionFalsa(), new EnVender.ImagenesFalsas(), new NavegadorFalso(), new GastoPorRegistrar(),
            new RelojFijo(Ahora), NullLogger<InicioViewModel>.Instance);
        return (new InicioPage(vm), []);
    }

    private static (Page, Action[]) Vender()
    {
        var vm = new VenderViewModel(
            new EnVender.VentasFalsas(), new EnVender.ProductosFalsos(), new EnVender.ImagenesFalsas(), new VentanasDeCajaFalsas(),
            new RecibosFalsos().ViewModel(), new RegistroFalso<VenderViewModel>());
        return (new VenderPage(vm),
        [
            () => vm.AgregarCommand.Execute(vm.Productos[0]),
            () => (vm.Cobro.EsCredito, vm.Cobro.Cliente) = (true, "Laura"),
            () => vm.CobrarCommand.Execute(null),
        ]);
    }

    private static (Page, Action[]) Ventas()
    {
        var consulta = new ConsultaFalsa();
        var reloj = new RelojFijo(Ahora);
        var detalle = new DetalleVentaViewModel(
            consulta, new VentasFalsas(), new CobrosFalsos(), new ImagenesFalsas(), new DialogosFalsos(), new RecibosFalsos().ViewModel(), reloj);
        var vm = new VentasViewModel(consulta, detalle, new VentaPorAbrir(), new ImagenesFalsas(), reloj);
        return (new VentasPage(vm),
        [
            () => ElegirFechas(vm.Fechas),
            () => vm.VentaSeleccionada = vm.Ventas[0],
            () => detalle.AbrirCommand.Execute(FormularioDeVenta.Abono),
            () => detalle.AbrirCommand.Execute(FormularioDeVenta.Correccion),
            () => detalle.AbrirCommand.Execute(FormularioDeVenta.Anulacion),
            () => detalle.VerReciboCommand.Execute(null),
        ]);
    }

    private static (Page, Action[]) Clientes()
    {
        var clientes = new ClientesFalsos();
        var reloj = new RelojFijo(DatosDeClientes.Ahora);
        var editor = new EditorDeClienteViewModel(
            clientes, new HistorialFalso(), new DialogosFalsos(), new NavegadorFalso(), new VentaPorAbrir(), reloj);
        var vm = new ClientesViewModel(clientes, editor, reloj);
        return (new ClientesPage(vm), [() => vm.ElegirCommand.Execute(vm.Clientes[0])]);
    }

    private static (Page, Action[]) Productos()
    {
        var bodega = new BodegaDePrueba();
        bodega.Agregar(BodegaDePrueba.Producto("Libreta larga", "Libretas", "LIB-01", minimo: 20, diasSinVender: 3));
        bodega.Agregar(BodegaDePrueba.Producto("Termo nylon", activo: false));
        bodega.Inventario.AlConsultar = _ => Task.FromResult<IReadOnlyList<Application.Inventario.MovimientoDeKardex>>(
            [MovimientosFalsos.Movimiento(TipoMovimiento.SalidaVenta, -2, 10, BodegaDePrueba.Hoy, "Carolina Ríos")]);
        return (new ProductosPage(bodega.ViewModel),
        [
            () => bodega.ViewModel.MostrarInactivos = true,
            () => bodega.ViewModel.FilaSeleccionada = bodega.ViewModel.Filas[0],
        ]);
    }

    private static (Page, Action[]) Kardex()
    {
        var kardex = new KardexDePrueba(ajustar: true);
        return (new KardexPage(kardex.ViewModel), [() => ElegirFechas(kardex.ViewModel.Fechas)]);
    }

    private static (Page, Action[]) Compras()
    {
        var tienda = new ComprasDePrueba().ConLasDeLaPlantilla();
        return (new ComprasPage(tienda.ViewModel), [() => tienda.Elegir(12), () => ElegirFechas(tienda.ViewModel.Fechas)]);
    }

    private static (Page, Action[]) Gastos()
    {
        var gastos = new GastosDePrueba();
        return (new GastosPage(gastos.ViewModel),
        [
            () => gastos.ViewModel.CorregirCommand.Execute(gastos.ViewModel.Variables[0]),
            () => ElegirFechas(gastos.ViewModel.Fechas),
        ]);
    }

    private static (Page, Action[]) Caja()
    {
        var caja = new CajaDePrueba();
        return (new CajaPage(caja.ViewModel),
        [
            .. new[] { CajaDePrueba.SinCerrar(), CajaDePrueba.Abierta(), CajaDePrueba.CerradaHoy() }
                .Select(estado => (Action)(() => MostrarCaja(caja, estado))),
        ]);
    }

    private static void MostrarCaja(CajaDePrueba caja, EstadoDeCaja estado)
    {
        caja.Servicio.Estado = estado;
        caja.ViewModel.CargarAsync().IsCompletedSuccessfully.ShouldBeTrue();
    }

    private static (Page, Action[]) DiasDeCaja()
    {
        var dias = new DiasDePrueba();
        return (new DiasDeCajaPage(dias.ViewModel), [() => dias.Elegir(19), () => ElegirFechas(dias.ViewModel.Fechas)]);
    }

    private static (Page, Action[]) Balance()
    {
        var servicio = new BalanceFalso();
        servicio.Guardados.Add(BalanceFalso.Resumen(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)));
        var guardados = new BalancesGuardadosViewModel(servicio, new DialogosFalsos());
        var vm = new BalanceViewModel(servicio, guardados, new RelojFijo(Ahora));
        return (new BalancePage(vm), [() => ElegirFechas(vm.Fechas), () => guardados.AbrirCommand.Execute(null)]);
    }

    private static (Page, Action[]) Ajustes()
    {
        var configuracion = new ConfiguracionFalsa();
        var dialogos = new DialogosFalsos();
        var marca = new MarcaDelNegocio(configuracion, new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance);
        var seguridad = new SeguridadViewModel(new AccesoFalso());
        var vm = new AjustesViewModel(
            new NegocioViewModel(configuracion, marca, new LogoViewModel(marca, dialogos), new DatosDelReciboViewModel()),
            new ColoresViewModel(marca),
            new ListasViewModel(new ListasFalsas(), dialogos),
            seguridad,
            new RespaldosViewModel(new RespaldosFalsos(), dialogos, new SistemaFalso(), new BloqueoDelPrograma(), new RelojFijo(Ahora)));
        return (new AjustesPage(vm),
        [
            .. vm.Pestanas.Select(p => (Action)(() => vm.ElegirCommand.Execute(p))),
            () =>
            {
                vm.ElegirCommand.Execute(vm.Pestanas.Single(p => p.Seccion == seguridad));
                seguridad.ContrasenaActual = AccesoFalso.Correcta;
                seguridad.GenerarCodigoCommand.Execute(null);
            },
        ]);
    }

    private static void ElegirFechas(PeriodoElegido fechas) =>
        fechas.Seleccionado = fechas.Opciones.Single(o => o.Periodo == Periodo.Rango);
}
