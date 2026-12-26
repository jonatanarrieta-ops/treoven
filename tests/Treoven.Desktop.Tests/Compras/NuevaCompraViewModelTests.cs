using System.Globalization;
using Treoven.Application.Compras;
using Treoven.Desktop.Compras;
using Treoven.Desktop.Tests.Ventas.Lista;
using ProductosFalsos = Treoven.Desktop.Tests.Ventas.Vender.ProductosFalsos;

namespace Treoven.Desktop.Tests.Compras;

public sealed class NuevaCompraViewModelTests
{
    private readonly ComprasFalsas _compras = new();
    private readonly ProductosFalsos _productos = new();
    private readonly NuevaCompraViewModel _nueva;
    private readonly List<LineaPorComprar> _enfocadas = [];
    private int _registradas;

    public NuevaCompraViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var reloj = new RelojFijo(new DateTimeOffset(ComprasDePrueba.Ahora, TimeSpan.FromHours(-5)));
        _nueva = new NuevaCompraViewModel(_compras, _productos, new ImagenesFalsas(), reloj) { Proveedor = "Temu" };
        _nueva.LineaPorEnfocar += (_, linea) => _enfocadas.Add(linea);
        _nueva.Registrada += (_, _) => _registradas++;
    }

    [Fact]
    public async Task Cargar_TraeProveedoresYFechaDeHoy()
    {
        await _nueva.CargarAsync();

        _nueva.Proveedores.ShouldBe(["Temu", "Textiles del Norte"]);
        _nueva.Fecha.ShouldBe(new DateTime(2026, 12, 22));
        (_nueva.SinLineas, _nueva.Buscando).ShouldBe((true, false));
        _nueva.MensajeSinLineas.ShouldBe("Busque cada producto que llegó para agregarlo.");
    }

    [Fact]
    public async Task Cargar_SinProductos_DiceDondeSeAgregan()
    {
        _productos.Todos.Clear();

        await _nueva.CargarAsync();

        _nueva.MensajeSinLineas.ShouldBe("Todavía no hay productos. Agréguelos primero en Productos.");
    }

    [Theory]
    [InlineData("LARGÁ", "Libreta larga")]
    [InlineData("ter-", "Termo nylon")]
    [InlineData("-01", "Libreta larga, Termo nylon")]
    [InlineData("zapato", "")]
    [InlineData("  ", "")]
    public async Task Buscar_PorNombreOCodigo(string texto, string esperados)
    {
        await _nueva.CargarAsync();

        _nueva.Texto = texto;

        string.Join(", ", _nueva.Resultados.Select(r => r.Producto.Nombre)).ShouldBe(esperados);
        _nueva.SinResultados.ShouldBe(esperados.Length == 0);
        _nueva.Buscando.ShouldBe(texto.Trim().Length > 0);
    }

    [Fact]
    public async Task Buscar_MuestraLaFotoYCuantosHay()
    {
        await _nueva.CargarAsync();

        _nueva.Texto = "termo";

        var termo = _nueva.Resultados.Single();
        termo.Foto.ShouldBe(new("Termo nylon", "miniaturas/abc.jpg"));
        termo.EnLaTienda.ShouldBe("Hay 5 en la tienda");
    }

    [Fact]
    public async Task Enter_AgregaElPrimero_LimpiaElBuscadorYVaASuCantidad()
    {
        await _nueva.CargarAsync();
        _nueva.Texto = "-01";

        _nueva.AgregarPrimeroCommand.Execute(null);

        var linea = _nueva.Lineas.ShouldHaveSingleItem();
        linea.Producto.Producto.Nombre.ShouldBe("Libreta larga");
        (linea.TextoCantidad, linea.TextoCosto).ShouldBe(("1", "14.900"));
        _nueva.Texto.ShouldBeEmpty();
        _enfocadas.ShouldBe([linea]);
    }

    [Fact]
    public async Task Enter_ConElCodigoCompleto_AgregaEse()
    {
        _productos.Todos.Insert(0, _productos.Todos[0] with { Id = Guid.CreateVersion7(), Nombre = "Agenda", Codigo = "TER-011" });
        await _nueva.CargarAsync();

        _nueva.Texto = "ter-01";
        _nueva.AgregarPrimeroCommand.Execute(null);

        _nueva.Lineas.Single().Producto.Producto.Nombre.ShouldBe("Termo nylon");
    }

    [Theory]
    [InlineData("")]
    [InlineData("zapato")]
    public async Task Enter_SinResultados_NoAgregaNiBorraLoEscrito(string texto)
    {
        await _nueva.CargarAsync();
        _nueva.Texto = texto;

        _nueva.AgregarPrimeroCommand.Execute(null);

        _nueva.Lineas.ShouldBeEmpty();
        _nueva.Texto.ShouldBe(texto);
        _enfocadas.ShouldBeEmpty();
    }

    [Fact]
    public async Task AgregarUnoQueYaEsta_VuelveASuLineaSinTocarla()
    {
        await _nueva.CargarAsync();
        var libreta = Agregar("libreta", "4", "15.000");
        Agregar("termo", "5", "8.000");

        Agregar("libreta");

        _nueva.Lineas.Count.ShouldBe(2);
        _enfocadas[^1].ShouldBeSameAs(libreta);
        (libreta.TextoCantidad, libreta.TextoCosto).ShouldBe(("4", "15.000"));
        _nueva.Texto.ShouldBeEmpty();
    }

    [Fact]
    public async Task Totales_SiguenLoEscrito()
    {
        await _nueva.CargarAsync();
        var libreta = Agregar("libreta", "4", "15.000");
        Agregar("termo", "5", "8.000");
        Totales().ShouldBe(("9 unidades", "$ 100.000", "$ 0", "$ 100.000"));

        var cambios = new List<string?>();
        _nueva.PropertyChanged += (_, e) => cambios.Add(e.PropertyName);
        _nueva.Cargos = "10.000";
        Totales().ShouldBe(("9 unidades", "$ 100.000", "$ 10.000", "$ 110.000"));
        cambios.ShouldBe(["Cargos", "ErrorDeCargos", "ValorDeCargos", "Total"], ignoreOrder: true);

        cambios.Clear();
        libreta.TextoCantidad = "";
        Totales().ShouldBe(("5 unidades", "$ 40.000", "$ 10.000", "$ 50.000"));
        cambios.ShouldBe(["Unidades", "Subtotal", "Total", "InvitaABuscar"], ignoreOrder: true);

        _nueva.QuitarCommand.Execute(libreta);
        _nueva.QuitarCommand.Execute(_nueva.Lineas[0]);
        Totales().ShouldBe(("0 unidades", "$ 0", "$ 10.000", "$ 10.000"));
        _nueva.SinLineas.ShouldBeTrue();
    }

    [Fact]
    public async Task Guardar_EnviaLoEscrito()
    {
        await _nueva.CargarAsync();
        (_nueva.Proveedor, _nueva.Contacto, _nueva.Nota, _nueva.Cargos) = ("Temu", "300 555 0142", "Pedido 7", "2.000");
        _nueva.Fecha = new DateTime(2026, 12, 20);
        Agregar("libreta", "4", "15.000,50");
        Agregar("termo", "2", "0");

        await _nueva.GuardarCommand.ExecuteAsync(null);

        var datos = _compras.Registradas.Single();
        (datos.Proveedor, datos.Contacto, datos.Nota, datos.CargosAdicionales, datos.Fecha)
            .ShouldBe(("Temu", "300 555 0142", "Pedido 7", 2_000m, new DateOnly(2026, 12, 20)));
        datos.Lineas.ShouldBe(
            [new LineaNueva(ProductosFalsos.Libreta, 4, 15_000.50m), new LineaNueva(ProductosFalsos.Termo, 2, 0m)]);
        (_nueva.NumeroRegistrado, _registradas, _nueva.Guardando).ShouldBe((13, 1, false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Guardar_DosVeces_RegistraUna(bool mientrasSeGuarda)
    {
        var registro = new TaskCompletionSource();
        _compras.Registro = registro.Task;
        await _nueva.CargarAsync();
        Agregar("libreta");

        var primero = _nueva.GuardarCommand.ExecuteAsync(null);
        _nueva.Guardando.ShouldBeTrue();
        var segundo = mientrasSeGuarda ? _nueva.GuardarCommand.ExecuteAsync(null) : null;
        registro.SetResult();
        await primero;
        await (segundo ?? _nueva.GuardarCommand.ExecuteAsync(null));

        _compras.Registradas.Count.ShouldBe(1);
        _registradas.ShouldBe(1);
    }

    [Fact]
    public async Task Guardar_ConErrorDelServicio_LoDiceYDejaVolverAIntentar()
    {
        await _nueva.CargarAsync();
        Agregar("libreta");
        _compras.Error = "Uno de los productos de la compra ya no existe.";
        await _nueva.GuardarCommand.ExecuteAsync(null);

        _nueva.Aviso.Mensaje.ShouldBe("Uno de los productos de la compra ya no existe.");
        (_nueva.NumeroRegistrado, _registradas).ShouldBe((null, 0));

        _nueva.Proveedor = "Textiles del Norte";
        _nueva.Aviso.EstaVisible.ShouldBeFalse();
        _compras.Error = null;
        await _nueva.GuardarCommand.ExecuteAsync(null);
        _nueva.NumeroRegistrado.ShouldBe(13);
    }

    [Fact]
    public async Task Guardar_SiSeCaeElRegistro_DejaVolverAIntentar()
    {
        await _nueva.CargarAsync();
        Agregar("libreta");
        _compras.Registro = Task.FromException(new InvalidOperationException("Disco lleno"));

        await Should.ThrowAsync<InvalidOperationException>(() => _nueva.GuardarCommand.ExecuteAsync(null));

        _nueva.Guardando.ShouldBeFalse();
        _nueva.AdvertenciaAlCerrar.ShouldNotBeNull();
        _compras.Registro = Task.CompletedTask;
        await _nueva.GuardarCommand.ExecuteAsync(null);
        _nueva.NumeroRegistrado.ShouldBe(13);
    }

    [Theory]
    [InlineData("0", "8.000", "\"Termo nylon\": la cantidad debe ser un número entero mayor que cero.")]
    [InlineData("5", "", "\"Termo nylon\": escriba el precio de compra por unidad, por ejemplo 15.600.")]
    public async Task Guardar_ConUnaLineaMala_NoGuardaYLaSenala(string cantidad, string costo, string mensaje)
    {
        await _nueva.CargarAsync();
        Agregar("libreta");
        var mala = Agregar("termo", cantidad, costo);
        _enfocadas.Clear();

        await _nueva.GuardarCommand.ExecuteAsync(null);

        _compras.Registradas.ShouldBeEmpty();
        (_nueva.Aviso.EstaVisible, _nueva.Aviso.Mensaje).ShouldBe((true, mensaje));
        _enfocadas.ShouldBe([mala]);

        mala.TextoCantidad = "7";
        _nueva.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData("12.00")]
    public async Task Guardar_ConLosCargosMalEscritos_NoGuardaYDicePorQue(string cargos)
    {
        const string Mensaje = "Escriba los cargos como un valor, por ejemplo 12.000, o déjelos vacíos.";
        await _nueva.CargarAsync();
        Agregar("libreta");
        _nueva.Cargos = cargos;
        _nueva.ErrorDeCargos.ShouldBe(Mensaje);

        await _nueva.GuardarCommand.ExecuteAsync(null);

        _compras.Registradas.ShouldBeEmpty();
        (_nueva.Aviso.EstaVisible, _nueva.Aviso.Mensaje).ShouldBe((true, Mensaje));

        _nueva.Cargos = " ";
        _nueva.ErrorDeCargos.ShouldBeNull();
        await _nueva.GuardarCommand.ExecuteAsync(null);
        _compras.Registradas.Single().CargosAdicionales.ShouldBe(0m);
    }

    [Fact]
    public async Task Guardar_ConUnaFechaQueNoSeEntiende_LaPide()
    {
        await _nueva.CargarAsync();
        Agregar("libreta");

        _nueva.AvisarFechaNoEntendida();
        (_nueva.Fecha, _nueva.Aviso.EstaVisible).ShouldBe((null, true));
        _nueva.Aviso.Mensaje.ShouldStartWith("La fecha no se entendió.");

        await _nueva.GuardarCommand.ExecuteAsync(null);
        _nueva.Aviso.Mensaje.ShouldBe("Elija la fecha de la compra.");
        _compras.Registradas.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Guardar_SinProveedor_LoPide(string proveedor)
    {
        await _nueva.CargarAsync();
        Agregar("libreta");
        _nueva.Proveedor = proveedor;

        await _nueva.GuardarCommand.ExecuteAsync(null);

        _nueva.Aviso.Mensaje.ShouldBe("Escriba el nombre del proveedor.");
        _compras.Registradas.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Temu", "", "", "")]
    [InlineData("", "300 000 0000", "", "")]
    [InlineData("", "", "12.000", "")]
    [InlineData("", "", "", "Llegó incompleta")]
    public async Task AdvertenciaAlCerrar_SinProductosPeroConAlgoEscrito(string proveedor, string contacto, string cargos, string nota)
    {
        await _nueva.CargarAsync();
        (_nueva.Proveedor, _nueva.Contacto, _nueva.Cargos, _nueva.Nota) = (proveedor, contacto, cargos, nota);

        _nueva.AdvertenciaAlCerrar.ShouldBe("¿Descartar esta compra? Lo que ya puso no se guardará.");
    }

    [Fact]
    public async Task AdvertenciaAlCerrar_SoloConAlgoSinGuardar()
    {
        _nueva.Proveedor = " ";
        await _nueva.CargarAsync();
        _nueva.AdvertenciaAlCerrar.ShouldBeNull();

        Agregar("libreta");
        _nueva.Proveedor = "Temu";
        _nueva.AdvertenciaAlCerrar.ShouldBe("¿Descartar esta compra? Lo que ya puso no se guardará.");

        await _nueva.GuardarCommand.ExecuteAsync(null);
        _nueva.AdvertenciaAlCerrar.ShouldBeNull();
    }

    private (string Unidades, string Subtotal, string Cargos, string Total) Totales() =>
        (_nueva.Unidades, _nueva.Subtotal, _nueva.ValorDeCargos, _nueva.Total);

    private LineaPorComprar Agregar(string texto, string? cantidad = null, string? costo = null)
    {
        _nueva.Texto = texto;
        _nueva.AgregarPrimeroCommand.Execute(null);
        _nueva.Lineas.ShouldNotBeEmpty();
        var linea = _nueva.Lineas[^1];
        linea.TextoCantidad = cantidad ?? linea.TextoCantidad;
        linea.TextoCosto = costo ?? linea.TextoCosto;
        return linea;
    }
}
