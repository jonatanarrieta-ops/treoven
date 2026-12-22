using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Ledger.Desktop.Compras;
using Ledger.Desktop.Tests.Dobles;
using static Ledger.Desktop.Tests.Compras.VentanaDeCompraAbierta;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;

namespace Ledger.Desktop.Tests.Compras;

// Buscar, corregir, guardar y cerrar. Lo que se ve está en VentanaNuevaCompraVistaTests.
[Collection(nameof(AplicacionDePrueba))]
public sealed class VentanaNuevaCompraTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void AlAbrir_YConF2_ElCursorEstaEnElBuscador() => Abrir(aplicacion, abierta =>
    {
        abierta.Buscador.IsKeyboardFocused.ShouldBeTrue();

        abierta.Buscador.Text = "li";
        abierta.Con<TextBox>("Cargos").Focus().ShouldBeTrue();
        Presionar(Key.F2);

        abierta.Buscador.IsKeyboardFocused.ShouldBeTrue();
        abierta.Buscador.SelectedText.ShouldBe("li");
    });

    [Fact]
    public void Enter_AgregaElPrimeroYDejaElCursorEnLaCantidad() => Abrir(aplicacion, abierta =>
    {
        abierta.Agregar("-01");

        abierta.Buscador.Text.ShouldBeEmpty();
        abierta.Con<Border>("PanelDeResultados").IsVisible.ShouldBeFalse();
        var cantidad = abierta.Campo(0, "Cantidad");
        cantidad.IsKeyboardFocused.ShouldBeTrue();
        cantidad.SelectedText.ShouldBe("1");

        // Tab sigue en el costo de la misma línea, y lo que se escriba lo reemplaza.
        Presionar(Key.Tab);
        var costo = abierta.Campo(0, "Costo");
        costo.IsKeyboardFocused.ShouldBeTrue();
        costo.SelectedText.ShouldBe("14.900");
        cantidad.Select(0, 0);
        Teclado.Presionar(Key.Tab, mayus: true);
        AplicacionDePrueba.Esperar();
        cantidad.SelectedText.ShouldBe("1");
    });

    [Fact]
    public void UnoQueYaEsta_LlevaASuCantidad() => Abrir(aplicacion, abierta =>
    {
        abierta.Agregar("libreta");
        abierta.Agregar("termo");
        abierta.Campo(1, "Cantidad").IsKeyboardFocused.ShouldBeTrue();

        abierta.Agregar("libreta");

        abierta.Vm.Lineas.Count.ShouldBe(2);
        abierta.Campo(0, "Cantidad").IsKeyboardFocused.ShouldBeTrue();
    });

    [Fact]
    public void Flechas_LleganAOtroResultado() => Abrir(aplicacion, abierta =>
    {
        abierta.Buscador.Text = "-01";
        AplicacionDePrueba.Esperar();

        Presionar(Key.Down);
        Presionar(Key.Down);
        Presionar(Key.Enter);

        abierta.Vm.Lineas.Single().Producto.Producto.Nombre.ShouldBe("Termo nylon");
        abierta.Campo(0, "Cantidad").IsKeyboardFocused.ShouldBeTrue();
    });

    [Fact]
    public void Quitar_DevuelveElCursorAlBuscador() => Abrir(aplicacion, abierta =>
    {
        abierta.Agregar("libreta");
        Descendientes<Button>(abierta.Con<ItemsControl>("Lineas")).Single().Focus().ShouldBeTrue();

        Presionar(Key.Enter);

        abierta.Vm.SinLineas.ShouldBeTrue();
        abierta.Buscador.IsKeyboardFocused.ShouldBeTrue();
    });

    // Con muchas líneas la mala puede no verse.
    [Theory]
    [InlineData("Cantidad")]
    [InlineData("Costo")]
    public void Guardar_ConUnaLineaMala_LlevaElCursorALoQueFalta(string campo) => Abrir(
        aplicacion,
        abierta =>
        {
            abierta.Vm.Lineas.Count.ShouldBe(0);
            AgregarTodos(abierta);
            var zona = abierta.Con<ScrollViewer>("ZonaDeLineas");
            abierta.Campo(0, campo).Text = "x";
            zona.ScrollToBottom();
            AplicacionDePrueba.Esperar();

            abierta.Con<Button>("Guardar").Focus().ShouldBeTrue();
            Presionar(Key.Enter);

            abierta.Servicio.Registradas.ShouldBeEmpty();
            abierta.Campo(0, campo).IsKeyboardFocused.ShouldBeTrue();
            zona.VerticalOffset.ShouldBe(0);
        },
        preparar: productos => VentanaNuevaCompraVistaTests.Llenar(productos, 30));

    // Como en cualquier lista de sugerencias: lo escrito se completa con el que ya existe.
    [Fact]
    public void EscribirUnProveedorConocido_LoSugiere() => Abrir(aplicacion, abierta =>
    {
        var proveedor = Descendientes<TextBox>(abierta.Con<ComboBox>("Proveedor")).Single();
        proveedor.Clear();
        proveedor.Focus().ShouldBeTrue();

        TextCompositionManager.StartComposition(new TextComposition(InputManager.Current, proveedor, "Tex"));
        AplicacionDePrueba.Esperar();

        proveedor.Text.ShouldBe("Textiles del Norte");
        proveedor.SelectedText.ShouldBe("tiles del Norte");
        abierta.Vm.Proveedor.ShouldBe("Textiles del Norte");
    });

    [Fact]
    public void UnaFechaQueNoSeEntiende_NoDejaPuestaLaDeAntes() => Abrir(aplicacion, abierta =>
    {
        var campo = Descendientes<TextBox>(abierta.Con<DatePicker>("Fecha")).Single();
        campo.Focus().ShouldBeTrue();
        campo.Text = "ayer";

        abierta.Buscador.Focus();
        AplicacionDePrueba.Esperar();

        abierta.Vm.Fecha.ShouldBeNull();
        abierta.Vm.Aviso.Mensaje.ShouldStartWith("La fecha no se entendió.");
    });

    [Fact]
    public void Esc_CierraPrimeroLaBusqueda() => Abrir(aplicacion, abierta =>
    {
        abierta.Buscador.Text = "libreta";
        AplicacionDePrueba.Esperar();
        Presionar(Key.Down);

        Presionar(Key.Escape);

        abierta.Buscador.Text.ShouldBeEmpty();
        abierta.Buscador.IsKeyboardFocused.ShouldBeTrue();
        abierta.Ventana.IsVisible.ShouldBeTrue();
    });

    [Theory]
    [InlineData(FormaDeCerrar.Cancelar)]
    [InlineData(FormaDeCerrar.Esc)]
    [InlineData(FormaDeCerrar.Equis)]
    public void Cerrar_Vacia_NoPregunta(FormaDeCerrar forma) => Abrir(aplicacion, abierta =>
    {
        abierta.Cerrar(forma);

        abierta.Ventana.IsVisible.ShouldBeFalse();
        abierta.Dialogos.Preguntas.ShouldBe(0);
        abierta.Vm.NumeroRegistrado.ShouldBeNull();
    });

    [Theory]
    [InlineData(FormaDeCerrar.Cancelar)]
    [InlineData(FormaDeCerrar.Esc)]
    [InlineData(FormaDeCerrar.Equis)]
    public void Cerrar_ConProductos_PreguntaAntesDePerderlos(FormaDeCerrar forma) => Abrir(aplicacion, abierta =>
    {
        abierta.Agregar("libreta");

        abierta.Cerrar(forma);

        abierta.Dialogos.Preguntas.ShouldBe(1);
        abierta.Dialogos.UltimoMensaje!.ShouldStartWith("¿Descartar esta compra?");
        abierta.Ventana.IsVisible.ShouldBeTrue();
        abierta.Vm.Lineas.Count.ShouldBe(1);

        abierta.Dialogos.Confirmar = true;
        abierta.Cerrar(forma);

        abierta.Dialogos.Preguntas.ShouldBe(2);
        abierta.Ventana.IsVisible.ShouldBeFalse();
        abierta.Servicio.Registradas.ShouldBeEmpty();
    });

    // El segundo toque llega antes de que se vea la pregunta: saldrían dos, una encima de la otra.
    [Fact]
    public void Cerrar_DosVecesSeguidas_PreguntaUna() => Abrir(aplicacion, abierta =>
    {
        abierta.Agregar("libreta");

        abierta.Ventana.Close();
        abierta.Ventana.Close();
        AplicacionDePrueba.Esperar();

        abierta.Dialogos.Preguntas.ShouldBe(1);
    });

    // Cancelar está deshabilitado mientras tanto.
    [Theory]
    [InlineData(FormaDeCerrar.Esc)]
    [InlineData(FormaDeCerrar.Equis)]
    public void Cerrar_MientrasSeGuarda_NoLaPierdeNiLaRepite(FormaDeCerrar forma) => Abrir(aplicacion, abierta =>
    {
        var registro = new TaskCompletionSource();
        abierta.Servicio.Registro = registro.Task;
        abierta.Agregar("libreta");
        GuardarDosVeces(abierta);

        abierta.Cerrar(forma);

        abierta.Ventana.IsVisible.ShouldBeTrue();
        abierta.Dialogos.Preguntas.ShouldBe(0);

        registro.SetResult();
        AplicacionDePrueba.Esperar();

        abierta.Ventana.IsVisible.ShouldBeFalse();
        abierta.Vm.NumeroRegistrado.ShouldBe(13);
        abierta.Servicio.Registradas.Count.ShouldBe(1);
        abierta.Dialogos.Preguntas.ShouldBe(0);
    });

    [Fact]
    public void Cerrar_MientrasSeGuardaYFalla_SigueAbiertaYLoDice() => Abrir(aplicacion, abierta =>
    {
        var registro = new TaskCompletionSource();
        (abierta.Servicio.Registro, abierta.Servicio.Error) = (registro.Task, "Uno de los productos de la compra ya no existe.");
        abierta.Agregar("libreta");
        GuardarDosVeces(abierta);
        abierta.Cerrar(FormaDeCerrar.Equis);

        registro.SetResult();
        AplicacionDePrueba.Esperar();

        abierta.Ventana.IsVisible.ShouldBeTrue();
        abierta.Vm.Aviso.Mensaje.ShouldBe("Uno de los productos de la compra ya no existe.");
        abierta.Vm.Lineas.Count.ShouldBe(1);
    });

    [Theory]
    [InlineData(true, 13)]
    [InlineData(false, null)]
    public void Mostrar_DevuelveElNumeroONuloSiSeCancela(bool guardar, int? esperado) => aplicacion.Ejecutar(() =>
    {
        var principal = new Window { Style = null };
        AplicacionDePrueba.Mostrar(principal);
        System.Windows.Application.Current.MainWindow = principal;
        var abierta = new VentanaDeCompraAbierta();
        AplicacionDePrueba.SacarDeLaPantalla(abierta.Ventana);
        abierta.Dialogos.Confirmar = true;

        // ShowDialog no vuelve hasta que la ventana se cierra: los pasos se dan con ella ya abierta.
        abierta.Ventana.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
        {
            abierta.Vm.AgregarCommand.Execute(new ProductoPorComprar(new Ventas.Vender.ProductosFalsos().Todos[0], new("Libreta", null)));
            if (guardar)
            {
                abierta.Vm.GuardarCommand.Execute(null);
            }

            // Si no se cerró sola, la prueba no se debe quedar esperando.
            abierta.Ventana.Close();
        });
        var mostrar = abierta.Ventana.MostrarAsync();
        principal.Close();

        mostrar.Result.ShouldBe(esperado);
        abierta.Dialogos.Preguntas.ShouldBe(guardar ? 0 : 1);
    });

    internal static void AgregarTodos(VentanaDeCompraAbierta abierta)
    {
        abierta.Vm.Texto = "producto";
        foreach (var producto in abierta.Vm.Resultados)
        {
            abierta.Vm.AgregarCommand.Execute(producto);
        }

        AplicacionDePrueba.Esperar();
    }

    // Los dos toques de un doble clic, como los recibe el botón.
    private static void GuardarDosVeces(VentanaDeCompraAbierta abierta)
    {
        var guardar = abierta.Con<Button>("Guardar");
        guardar.Focus().ShouldBeTrue();
        Presionar(Key.Enter);
        guardar.Focus();
        Presionar(Key.Enter);
        abierta.Vm.Guardando.ShouldBeTrue();
        abierta.Servicio.Registradas.Count.ShouldBe(1);
    }
}
