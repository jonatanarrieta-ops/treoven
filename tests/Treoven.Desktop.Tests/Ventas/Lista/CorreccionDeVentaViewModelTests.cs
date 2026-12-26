using System.Globalization;
using Treoven.Application.Productos;
using Treoven.Application.Ventas;
using Treoven.Desktop.Ventas;
using Treoven.Desktop.Ventas.Lista;
using Treoven.Domain.Ventas;
using static Treoven.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Treoven.Desktop.Tests.Ventas.Lista;

public sealed class CorreccionDeVentaViewModelTests
{
    private static readonly VentaDetalle DeLaura = new(
        VentaDos, 2, new DateTime(2026, 12, 14, 9, 0, 0), "Laura", "3001234567", "Tienda física", Tienda, CondicionDePago.Credito,
        96_000m, 10m, 9_600m, 70_000m, false, null, null, [], [Pago(Efectivo)], FechaAcordada);

    private readonly CorreccionDeVentaViewModel _correccion = new();

    public CorreccionDeVentaViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _correccion.MostrarOpciones(new OpcionesDeVenta(
            [new CanalResumen(Tienda, "Tienda física", false)],
            [new OpcionDeLista(Efectivo, "Efectivo"), new OpcionDeLista(Transferencia, "Transferencia")],
            [
                new ClienteResumen(Guid.CreateVersion7(), "Laura", "3001234567"),
                new ClienteResumen(Guid.CreateVersion7(), "Marta", "3209999999"),
                new ClienteResumen(Guid.CreateVersion7(), "Pedro Pérez", null),
            ]));
    }

    [Fact]
    public void Empezar_MuestraLoQueTieneLaVenta()
    {
        _correccion.Empezar(DeLaura);

        _correccion.ArmarDatos().Valor.ShouldBe(new DatosDeVentaEditados("Laura", "3001234567", Tienda, null, FechaAcordada));
        _correccion.ArmarComision().Valor.ShouldBe(10m);
        _correccion.TieneCambios.ShouldBeFalse();
    }

    [Theory]
    [InlineData("Marta", "3209999999")]
    [InlineData("Pedro Pérez", "")]
    [InlineData("Laura Gómez", "")]
    [InlineData("", "")]
    public void CambiarDeCliente_NoLeLlevaElContactoDelAnterior(string siguiente, string esperado)
    {
        _correccion.Empezar(DeLaura);

        for (int i = 1; i <= siguiente.Length; i++)
        {
            _correccion.Cliente = siguiente[..i];
        }

        _correccion.Cliente = siguiente;

        _correccion.ArmarDatos().Valor.Contacto.ShouldBe(esperado);
    }

    [Fact]
    public void ContactoDeUnNombreNuevo_NoPasaAUnGuardadoQueEmpiezaIgual()
    {
        _correccion.Empezar(DeLaura);
        _correccion.Cliente = "Pedro";
        _correccion.Contacto = "3110000000";

        _correccion.Cliente = "Pedro Pérez";

        _correccion.ArmarDatos().Valor.Contacto.ShouldBe(string.Empty);
    }

    [Fact]
    public void Empezar_OlvidaElContactoEscritoEnLaVentaAnterior()
    {
        _correccion.Empezar(DeLaura);
        _correccion.Cliente = "Pablo";
        _correccion.Contacto = "3110000000";

        _correccion.Empezar(DeLaura);
        _correccion.Cliente = "Pablo";

        _correccion.Contacto.ShouldBeEmpty();
    }

    [Fact]
    public void BorrarElContacto_DelClienteDeLaVenta_LoPide()
    {
        _correccion.Empezar(DeLaura);
        _correccion.ArmarDatos().Valor.BorrarContacto.ShouldBeFalse();

        _correccion.Contacto = " ";

        _correccion.TieneCambios.ShouldBeTrue();
        _correccion.ArmarDatos().Valor.BorrarContacto.ShouldBeTrue();
    }

    [Fact]
    public void BorrarElContactoYCambiarDeCliente_NoBorraElDelOtro()
    {
        _correccion.Empezar(DeLaura);
        _correccion.Contacto = string.Empty;

        _correccion.Cliente = "Marta";

        _correccion.Contacto.ShouldBe("3209999999");
        _correccion.ArmarDatos().Valor.BorrarContacto.ShouldBeFalse();

        _correccion.Contacto = string.Empty;
        _correccion.ArmarDatos().Valor.BorrarContacto.ShouldBeTrue();
    }

    [Theory]
    [InlineData("Pedro Pérez")]
    [InlineData("Pablo")]
    [InlineData("")]
    public void ClienteSinContactoGuardado_NoPideBorrarNada(string cliente)
    {
        _correccion.Empezar(DeLaura);
        _correccion.Cliente = cliente;
        _correccion.Contacto = "3110000000";
        _correccion.Contacto = string.Empty;

        _correccion.ArmarDatos().Valor.BorrarContacto.ShouldBeFalse();
    }

    [Fact]
    public void ContactoPropuestoPorElPrograma_NoEsUnCambio()
    {
        _correccion.Empezar(DeLaura);

        _correccion.MostrarOpciones(new OpcionesDeVenta(
            [new CanalResumen(Tienda, "Tienda física", false)], [], [new ClienteResumen(Guid.CreateVersion7(), "Laura", "3225556677")]));

        _correccion.Contacto.ShouldBe("3225556677");
        _correccion.TieneCambios.ShouldBeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("3225556677")]
    public void VolverAEscribirElContactoDeAntesMientrasSeGuarda_QuedaPorGuardar(string enviado)
    {
        _correccion.Empezar(DeLaura);
        _correccion.Contacto = enviado;
        var datos = _correccion.ArmarDatos().Valor;
        _correccion.Contacto = "3001234567";

        _correccion.AnotarDatosGuardados(datos);

        _correccion.TieneCambios.ShouldBeTrue();
        _correccion.Cliente.ShouldBe("Laura");
        _correccion.MostrarOpciones(new OpcionesDeVenta(
            [new CanalResumen(Tienda, "Tienda física", false)], [],
            [new ClienteResumen(Guid.CreateVersion7(), "Laura", enviado.Length == 0 ? null : enviado)]));
        _correccion.ArmarDatos().Valor.Contacto.ShouldBe("3001234567");
        _correccion.TieneCambios.ShouldBeTrue();
    }

    [Fact]
    public void GuardarElContacto_NoDejaCambiosPendientes()
    {
        _correccion.Empezar(DeLaura);
        _correccion.Contacto = string.Empty;

        _correccion.AnotarDatosGuardados(_correccion.ArmarDatos().Valor);

        _correccion.TieneCambios.ShouldBeFalse();
        _correccion.Contacto.ShouldBeEmpty();
    }

    [Fact]
    public void ClienteRenombrado_LaCorreccionLoSigueYNoEsUnCambio()
    {
        var laura = _correccion.Clientes[0];
        _correccion.Empezar(DeLaura);

        _correccion.MostrarOpciones(new OpcionesDeVenta(
            [new CanalResumen(Tienda, "Tienda física", false)], [], [laura with { Nombre = "Laura Gómez" }]));

        _correccion.Cliente.ShouldBe("Laura Gómez");
        _correccion.TieneCambios.ShouldBeFalse();
    }

    [Fact]
    public void BorrarElContactoDeUnClienteNuevoMientrasSeGuarda_QuedaPorGuardar()
    {
        _correccion.Empezar(DeLaura);
        _correccion.Cliente = "Pablo";
        _correccion.Contacto = "311";
        var datos = _correccion.ArmarDatos().Valor;
        _correccion.Contacto = string.Empty;

        _correccion.AnotarDatosGuardados(datos);
        _correccion.TieneCambios.ShouldBeTrue();

        _correccion.MostrarOpciones(new OpcionesDeVenta(
            [new CanalResumen(Tienda, "Tienda física", false)], [], [new ClienteResumen(Guid.CreateVersion7(), "Pablo", "311")]));
        _correccion.Cliente.ShouldBe("Pablo");
        _correccion.Contacto.ShouldBeEmpty();
        _correccion.TieneCambios.ShouldBeTrue();
        _correccion.ArmarDatos().Valor.BorrarContacto.ShouldBeTrue();
    }

    [Theory]
    [InlineData("Pablo", "311")]
    [InlineData("Pablo", "")]
    [InlineData("laura", "311")]
    [InlineData("", "")]
    public void GuardarConOtroCliente_NoDejaCambiosPendientes(string cliente, string contacto)
    {
        _correccion.Empezar(DeLaura);
        _correccion.Cliente = cliente;
        _correccion.Contacto = contacto;

        _correccion.AnotarDatosGuardados(_correccion.ArmarDatos().Valor);

        _correccion.TieneCambios.ShouldBeFalse();
        _correccion.Clientes.ShouldAllBe(c => c.Nombre.Length > 0);
    }

    [Fact]
    public void Corregir_VentaDeContado_NoMuestraLaFecha()
    {
        _correccion.Empezar(DeLaura with { Condicion = CondicionDePago.Contado, Saldo = 0m, FechaAcordada = null });

        _correccion.EsCredito.ShouldBeFalse();
        _correccion.ArmarDatos().Valor.ShouldBe(new DatosDeVentaEditados("Laura", "3001234567", Tienda, Efectivo, null));
    }

    [Fact]
    public void MetodoQueYaNoSeUsa_NoSeCambiaPorOtro()
    {
        _correccion.Empezar(DeLaura with { Condicion = CondicionDePago.Contado, Pagos = [Pago(Guid.CreateVersion7())] });

        _correccion.ArmarDatos().Valor.MetodoPagoDeContado.ShouldBeNull();
    }

    [Fact]
    public void QuitarLaFecha_LaEnviaVacia()
    {
        _correccion.Empezar(DeLaura);
        _correccion.FechaAcordada = null;

        _correccion.ArmarDatos().Valor.FechaAcordada.ShouldBeNull();
    }

    [Fact]
    public void FechaQueNoSeEntendio_AvisaUnaVez()
    {
        _correccion.Empezar(DeLaura);
        _correccion.AvisarFechaNoEntendida();

        _correccion.ArmarDatos().Error.ShouldBe(MensajesDeVenta.FechaNoEntendida);
        _correccion.ArmarDatos().EsExitoso.ShouldBeTrue();
    }

    [Fact]
    public void CanalDesactivado_SeVeSoloEnSuVentaYNoCuentaComoCambio()
    {
        var whatsApp = Guid.CreateVersion7();
        var opciones = new OpcionesDeVenta([new CanalResumen(Tienda, "Tienda física", false)], [], []);

        _correccion.Empezar(DeLaura with { CanalId = whatsApp, Canal = "WhatsApp" });
        _correccion.MostrarOpciones(opciones);

        _correccion.Canal!.Nombre.ShouldBe("WhatsApp");
        _correccion.ArmarDatos().Valor.CanalVentaId.ShouldBe(whatsApp);
        _correccion.TieneCambios.ShouldBeFalse();

        _correccion.Empezar(DeLaura);
        _correccion.Canales.Select(c => c.Nombre).ShouldBe(["Tienda física"]);
        _correccion.Canal!.Id.ShouldBe(Tienda);
    }

    [Fact]
    public void SinCanal_Avisa()
    {
        _correccion.Empezar(DeLaura);
        _correccion.Canal = null;

        _correccion.ArmarDatos().Error.ShouldBe("Elija el canal de venta.");
    }

    private static PagoRegistrado Pago(Guid metodo) =>
        PagoVigente(PagoCinco, new DateTime(2026, 12, 14, 9, 0, 0), 26_000m, "Efectivo", metodo);
}
