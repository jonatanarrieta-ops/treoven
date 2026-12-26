using System.Globalization;
using Ivranoq.Application.Productos;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Productos;
using Ivranoq.Desktop.Tests.Dobles;
using static Ivranoq.Desktop.Tests.Productos.EdicionDeProductosFalsa;

namespace Ivranoq.Desktop.Tests.Productos;

public sealed class ProductoViewModelTests
{
    private static readonly Guid Libreta = Guid.CreateVersion7();

    private readonly EdicionDeProductosFalsa _servicio = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly ProductoViewModel _viewModel;
    private bool? _cerradoConGuardado;

    public ProductoViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _viewModel = new ProductoViewModel(_servicio, new RutasFalsas(), _dialogos);
        _viewModel.CerrarSolicitado += (_, guardado) => _cerradoConGuardado = guardado;
    }

    [Fact]
    public async Task Cargar_ProductoQueYaNoExiste_AvisaSinFallar()
    {
        _servicio.Existe = false;

        (await _viewModel.CargarAsync(Libreta)).ShouldBeFalse();

        _dialogos.UltimoAviso.ShouldBe("Ese producto ya no existe. La lista se va a actualizar.");
    }

    [Fact]
    public async Task Guardar_Nuevo_EnviaLosValoresInterpretadosYCierra()
    {
        await _viewModel.CargarAsync(null);
        Llenar(costo: "14.900", precio: "$ 35.000", stockInicial: "9", minimo: "2");
        _viewModel.CategoriaSeleccionada = _viewModel.Categorias[1];

        await _viewModel.GuardarCommand.ExecuteAsync(null);

        var (datos, stock) = _servicio.Creado!.Value;
        datos.Costo.ShouldBe(14_900m);
        datos.PrecioVenta.ShouldBe(35_000m);
        datos.StockMinimo.ShouldBe(2);
        datos.CategoriaId.ShouldBe(Libretas);
        stock.ShouldBe(9);
        _cerradoConGuardado.ShouldBe(true);
    }

    [Theory]
    [InlineData("", "35.000", "precio real")]
    [InlineData("14.900", "abc", "precio de venta")]
    public async Task Guardar_PrecioInvalido_AvisaYNoGuarda(string costo, string precio, string mensaje)
    {
        await _viewModel.CargarAsync(null);
        Llenar(costo: costo, precio: precio);

        await _viewModel.GuardarCommand.ExecuteAsync(null);

        _viewModel.Aviso.Mensaje.ShouldContain(mensaje);
        _servicio.Creado.ShouldBeNull();
        _cerradoConGuardado.ShouldBeNull();
    }

    [Fact]
    public async Task Guardar_ConPuntoDeMilesEnElStock_LoLeeComoMil()
    {
        await _viewModel.CargarAsync(null);
        Llenar(stockInicial: "1.000", minimo: "1.200");

        await _viewModel.GuardarCommand.ExecuteAsync(null);

        var (datos, stock) = _servicio.Creado!.Value;
        (stock, datos.StockMinimo).ShouldBe((1_000, 1_200));
    }

    [Theory]
    [InlineData("77012345", "", "\"Stock inicial\": la cantidad no puede pasar de 999.999.")]
    [InlineData("7701234567890", "", "\"Stock inicial\": la cantidad no puede pasar de 999.999.")]
    [InlineData("1.000.000", "", "\"Stock inicial\": la cantidad no puede pasar de 999.999.")]
    [InlineData("0", "77012345", "\"Stock mínimo\": la cantidad no puede pasar de 999.999.")]
    [InlineData("1.00", "", "El stock inicial debe ser un número entero.")]
    [InlineData("0", "2,5", "El stock mínimo debe ser un número entero.")]
    public async Task Guardar_ConStockPasadoElMaximoOMalEscrito_LoDice(string inicial, string minimo, string error)
    {
        await _viewModel.CargarAsync(null);
        Llenar(stockInicial: inicial, minimo: minimo);

        await _viewModel.GuardarCommand.ExecuteAsync(null);

        _viewModel.Aviso.Mensaje.ShouldBe(error);
        _servicio.Creado.ShouldBeNull();
    }

    [Fact]
    public async Task Guardar_ErrorDelServicio_SeMuestraYNoCierra()
    {
        await _viewModel.CargarAsync(null);
        Llenar();
        _servicio.ErrorAlGuardar = "Ya existe otro producto con el código LIB-01.";

        await _viewModel.GuardarCommand.ExecuteAsync(null);

        _viewModel.Aviso.Mensaje.ShouldBe("Ya existe otro producto con el código LIB-01.");
        _cerradoConGuardado.ShouldBeNull();
    }

    [Fact]
    public async Task NuevaCategoria_SeAgregaYQuedaElegida()
    {
        await _viewModel.CargarAsync(null);
        _dialogos.TextoEscrito = "  Marcadores ";

        await _viewModel.NuevaCategoriaCommand.ExecuteAsync(null);

        _viewModel.Categorias.Count.ShouldBe(4);
        _viewModel.CategoriaSeleccionada.ShouldBe(new Opcion(Marcadores, "Marcadores"));
    }

    [Fact]
    public async Task NuevaCategoria_SiCancelaNoCambiaNada()
    {
        await _viewModel.CargarAsync(null);
        _dialogos.TextoEscrito = null;

        await _viewModel.NuevaCategoriaCommand.ExecuteAsync(null);

        _viewModel.Categorias.Count.ShouldBe(3);
        _viewModel.CategoriaSeleccionada!.Id.ShouldBeNull();
    }

    [Fact]
    public async Task PrecioPorDebajoDelCosto_YMargen()
    {
        await _viewModel.CargarAsync(null);

        Llenar(costo: "20.000", precio: "35.000");
        _viewModel.PrecioPorDebajoDelCosto.ShouldBeFalse();
        _viewModel.Margen.ShouldBe("Ganancia por unidad: $ 15.000 (42 %)");

        _viewModel.PrecioVenta = "15.000";
        _viewModel.PrecioPorDebajoDelCosto.ShouldBeTrue();
    }

    [Fact]
    public async Task ElegirOtraImagen_DescartaLaQueSeHabiaPreparado()
    {
        await _viewModel.CargarAsync(null);
        _dialogos.Archivo = "foto1.jpg";
        await _viewModel.Foto.ElegirCommand.ExecuteAsync(null);
        _dialogos.Archivo = "foto2.jpg";
        await _viewModel.Foto.ElegirCommand.ExecuteAsync(null);

        _servicio.Descartadas.ShouldBe(["img1"]);
        _viewModel.Foto.Ruta.ShouldBe("detalle/img2");
    }

    [Fact]
    public async Task ElegirArchivoQueNoEsImagen_AvisaYConservaLaAnterior()
    {
        await _viewModel.CargarAsync(null);
        _dialogos.Archivo = "foto1.jpg";
        await _viewModel.Foto.ElegirCommand.ExecuteAsync(null);
        _dialogos.Archivo = "notas.txt";
        await _viewModel.Foto.ElegirCommand.ExecuteAsync(null);

        _viewModel.Aviso.Mensaje.ShouldBe("El archivo no es una imagen válida.");
        _viewModel.Foto.Ruta.ShouldBe("detalle/img1");
        _servicio.Descartadas.ShouldBeEmpty();
    }

    [Fact]
    public async Task CerrarSinGuardar_DescartaLaImagenPreparada()
    {
        await _viewModel.CargarAsync(null);
        _dialogos.Archivo = "foto1.jpg";
        await _viewModel.Foto.ElegirCommand.ExecuteAsync(null);

        _viewModel.CancelarCommand.Execute(null);
        _viewModel.DescartarSiNoSeGuardo();

        _servicio.Descartadas.ShouldBe(["img1"]);
        _cerradoConGuardado.ShouldBe(false);
    }

    [Fact]
    public async Task Guardar_MientrasSePreparaLaFoto_LoDiceYDespuesLaIncluye()
    {
        await _viewModel.CargarAsync(null);
        Llenar();
        _servicio.PreparacionPendiente = new TaskCompletionSource();
        _dialogos.Archivo = "foto1.jpg";
        var preparando = _viewModel.Foto.ElegirCommand.ExecuteAsync(null);

        await _viewModel.GuardarCommand.ExecuteAsync(null);

        _viewModel.Aviso.Mensaje.ShouldBe("Espere a que la foto esté lista y guarde de nuevo.");
        _servicio.Creado.ShouldBeNull();
        _cerradoConGuardado.ShouldBeNull();

        _servicio.PreparacionPendiente.SetResult();
        await preparando;
        _viewModel.Aviso.EstaVisible.ShouldBeFalse();
        await _viewModel.GuardarCommand.ExecuteAsync(null);

        _servicio.Creado!.Value.Datos.ImagenNueva.ShouldBe("img1");
    }

    [Fact]
    public async Task CerrarMientrasSePreparaLaFoto_LaDescartaCuandoTermina()
    {
        await _viewModel.CargarAsync(null);
        _servicio.PreparacionPendiente = new TaskCompletionSource();
        _dialogos.Archivo = "foto1.jpg";
        var preparando = _viewModel.Foto.ElegirCommand.ExecuteAsync(null);

        _viewModel.CancelarCommand.Execute(null);
        _viewModel.DescartarSiNoSeGuardo();
        _servicio.PreparacionPendiente.SetResult();
        await preparando;

        _servicio.Descartadas.ShouldBe(["img1"]);
    }

    [Fact]
    public async Task GuardarConImagen_NoLaDescartaAlCerrar()
    {
        await _viewModel.CargarAsync(null);
        Llenar();
        _dialogos.Archivo = "foto1.jpg";
        await _viewModel.Foto.ElegirCommand.ExecuteAsync(null);

        await _viewModel.GuardarCommand.ExecuteAsync(null);
        _viewModel.DescartarSiNoSeGuardo();

        _servicio.Creado!.Value.Datos.ImagenNueva.ShouldBe("img1");
        _servicio.Descartadas.ShouldBeEmpty();
    }

    [Fact]
    public async Task Editar_CargaLosDatosParaEditar()
    {
        await _viewModel.CargarAsync(Libreta);

        _viewModel.EsNuevo.ShouldBeFalse();
        _viewModel.Titulo.ShouldBe("Editar producto");
        _viewModel.Costo.ShouldBe("14.900");
        _viewModel.PrecioVenta.ShouldBe("35.000");
        _viewModel.StockActual.ShouldBe(9);
        _viewModel.CategoriaSeleccionada!.Nombre.ShouldBe("Libretas");
        _viewModel.Foto.Ruta.ShouldBe("detalle/imgExistente");
    }

    [Fact]
    public void AdvertenciaAlCerrar_SinHaberCargadoNada_NoPregunta() => _viewModel.AdvertenciaAlCerrar.ShouldBeNull();

    [Fact]
    public async Task AdvertenciaAlCerrar_SoloSiAlgoCambio()
    {
        await _viewModel.CargarAsync(null);
        _viewModel.AdvertenciaAlCerrar.ShouldBeNull();

        _viewModel.Nombre = "Lib";
        _viewModel.AdvertenciaAlCerrar.ShouldBe("¿Descartar este producto? Lo que escribió no se guardará.");
        _viewModel.Nombre = "";
        _viewModel.AdvertenciaAlCerrar.ShouldBeNull();

        _dialogos.Archivo = "foto1.jpg";
        await _viewModel.Foto.ElegirCommand.ExecuteAsync(null);
        _viewModel.AdvertenciaAlCerrar.ShouldNotBeNull();
    }

    [Fact]
    public async Task Guardar_AlEditar_CambiaEseProductoYNoCreaOtro()
    {
        await _viewModel.CargarAsync(Libreta);
        _viewModel.Nombre = "Libreta corta";
        _viewModel.PrecioVenta = "38.000";

        await _viewModel.GuardarCommand.ExecuteAsync(null);

        _servicio.Editado.ShouldBe(
            (Libreta, new ProductoEditado("LIB-01", "Libreta corta", Libretas, 14_900m, 38_000m, 2)));
        _servicio.Creado.ShouldBeNull();
        _cerradoConGuardado.ShouldBe(true);
    }

    [Fact]
    public async Task AdvertenciaAlCerrar_AlEditar_DiceElProductoYDespuesDeGuardarNo()
    {
        await _viewModel.CargarAsync(Libreta);
        _viewModel.AdvertenciaAlCerrar.ShouldBeNull();

        _viewModel.Nombre = "Otra";
        _viewModel.AdvertenciaAlCerrar.ShouldBe(
            "¿Descartar los cambios de \"Libreta larga con pasta\"? Lo que escribió no se guardará.");

        await _viewModel.GuardarCommand.ExecuteAsync(null);
        _viewModel.AdvertenciaAlCerrar.ShouldBeNull();
    }

    [Fact]
    public async Task Eliminar_SiNoConfirma_NoElimina()
    {
        await _viewModel.CargarAsync(Libreta);
        _dialogos.Confirmar = false;

        await _viewModel.EliminarCommand.ExecuteAsync(null);

        _servicio.Eliminado.ShouldBeNull();
        _cerradoConGuardado.ShouldBeNull();
    }

    [Fact]
    public async Task Eliminar_Confirmado_EliminaYCierra()
    {
        await _viewModel.CargarAsync(Libreta);

        await _viewModel.EliminarCommand.ExecuteAsync(null);

        _servicio.Eliminado.ShouldBe(Libreta);
        _cerradoConGuardado.ShouldBe(true);
    }

    private void Llenar(
        string costo = "14.900", string precio = "35.000", string stockInicial = "0", string minimo = "")
    {
        _viewModel.Nombre = "Libreta larga con pasta";
        _viewModel.Costo = costo;
        _viewModel.PrecioVenta = precio;
        _viewModel.StockInicial = stockInicial;
        _viewModel.StockMinimo = minimo;
    }
}
