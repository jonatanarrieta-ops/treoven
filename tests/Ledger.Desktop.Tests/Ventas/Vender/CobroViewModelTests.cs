using System.Globalization;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Vender;

namespace Ledger.Desktop.Tests.Ventas.Vender;

public sealed class CobroViewModelTests
{
    private static readonly DateTime Acordada = new(2027, 1, 15);
    private static readonly LineaVentaNueva[] Lineas = [new(Guid.CreateVersion7(), 1, 48_000m)];

    private readonly VentasFalsas _ventas = new();
    private readonly CobroViewModel _cobro = new();

    public CobroViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _cobro.MostrarOpciones(_ventas.Opciones);
        _cobro.MostrarTotal(48_000m);
    }

    [Fact]
    public void MostrarOpciones_EligeLasPrimeras()
    {
        _cobro.CanalSeleccionado!.Nombre.ShouldBe("Tienda física");
        _cobro.MetodoSeleccionado!.Nombre.ShouldBe("Efectivo");
    }

    [Fact]
    public void Comision_SoloCuentaConLaCasillaMarcada()
    {
        _cobro.Comision = "10";

        _cobro.ComisionValor.ShouldBe("$ 0");

        _cobro.AplicarComision = true;

        _cobro.ComisionValor.ShouldBe("$ 4.800");
        _cobro.Neto.ShouldBe("$ 43.200");
    }

    [Theory]
    [InlineData("7,5")]
    [InlineData("7.5")]
    public void Comision_ConPuntoOConComa_EsElMismoDecimal(string escrita)
    {
        _cobro.AplicarComision = true;
        _cobro.Comision = escrita;

        _cobro.ComisionValor.ShouldBe("$ 3.600");
        _cobro.Armar(Lineas).Valor.PorcentajeComision.ShouldBe(7.5m);
    }

    [Fact]
    public void Armar_ConElAbonoEnDecimalesConPunto_NoLoTomaPorMiles()
    {
        _cobro.EsCredito = true;
        _cobro.Abono = "20.00";

        _cobro.Armar(Lineas).Error!.ShouldStartWith("Escriba el abono");
    }

    [Fact]
    public void Credito_MuestraLoQueQuedaDebiendo()
    {
        _cobro.EsCredito = true;

        _cobro.Abono = "8.000";

        _cobro.Saldo.ShouldBe("$ 40.000");
        _cobro.TextoMetodo.ShouldBe("Abono con");
    }

    [Fact]
    public void TextoCobrar_DiceQueVaAPasar()
    {
        _cobro.MostrarTotal(218_000m);

        _cobro.TextoCobrar.ShouldBe("Cobrar $ 218.000 · F12");

        _cobro.EsCredito = true;

        _cobro.TextoCobrar.ShouldBe("Registrar crédito · F12");
    }

    [Fact]
    public void Armar_DeContado_NoEnviaAbonoNiFecha()
    {
        _cobro.EsCredito = true;
        _cobro.Abono = "10.000";
        _cobro.FechaAcordada = Acordada;
        _cobro.EsCredito = false;

        var venta = _cobro.Armar(Lineas).Valor;

        venta.EsCredito.ShouldBeFalse();
        venta.AbonoInicial.ShouldBe(0m);
        venta.FechaAcordada.ShouldBeNull();
        venta.Lineas.ShouldBe(Lineas);
    }

    [Fact]
    public void Armar_ACredito_EnviaLaFechaAcordada()
    {
        _cobro.EsCredito = true;
        _cobro.Abono = "10.000";
        _cobro.FechaAcordada = Acordada;

        var venta = _cobro.Armar(Lineas).Valor;

        venta.AbonoInicial.ShouldBe(10_000m);
        venta.FechaAcordada.ShouldBe(new DateOnly(2027, 1, 15));
    }

    [Fact]
    public void Armar_SinCasillaDeComision_NoEnviaPorcentaje()
    {
        _cobro.Comision = "10";

        _cobro.Armar(Lineas).Valor.PorcentajeComision.ShouldBeNull();
    }

    [Fact]
    public void Armar_ConNumerosMalEscritos_DiceCual()
    {
        _cobro.AplicarComision = true;
        _cobro.Comision = "diez";
        _cobro.Armar(Lineas).Error!.ShouldStartWith("Escriba el porcentaje de la comisión");

        _cobro.AplicarComision = false;
        _cobro.EsCredito = true;
        _cobro.Abono = "algo";
        _cobro.Armar(Lineas).Error!.ShouldStartWith("Escriba el abono");
    }

    // El campo borra solo una fecha que no entiende: sin este freno, el crédito quedaría sin fecha y sin aviso.
    [Fact]
    public void Armar_ConUnaFechaQueNoSeEntendio_AvisaUnaVez()
    {
        _cobro.EsCredito = true;
        _cobro.AvisarFechaNoEntendida();

        _cobro.Armar(Lineas).Error.ShouldBe(MensajesDeVenta.FechaNoEntendida);
        _cobro.Armar(Lineas).EsExitoso.ShouldBeTrue();
    }

    // La lista de la pantalla suelta lo elegido, y hasta el nombre escrito, cuando se vacía para recargarla.
    [Theory]
    [InlineData("Laura", "otro")]
    [InlineData("Laura", "")]
    [InlineData("Pedro", "otro")]
    public void MostrarOpciones_DeNuevo_ConservaLoElegido(string cliente, string contacto)
    {
        TablaSimulada.Conectar(_cobro.Canales, () => _cobro.CanalSeleccionado = null);
        TablaSimulada.Conectar(_cobro.MetodosPago, () => _cobro.MetodoSeleccionado = null);
        TablaSimulada.Conectar(_cobro.Clientes, () => _cobro.Cliente = string.Empty);
        _cobro.CanalSeleccionado = VentasFalsas.WhatsApp;
        _cobro.MetodoSeleccionado = _cobro.MetodosPago[1];
        _cobro.Cliente = cliente;
        _cobro.Contacto = contacto;

        _cobro.MostrarOpciones(_ventas.Opciones with
        {
            MetodosPago = [new OpcionDeLista(VentasFalsas.Transferencia, "Transferencia bancaria")],
        });

        _cobro.CanalSeleccionado.ShouldBe(VentasFalsas.WhatsApp);
        _cobro.MetodoSeleccionado!.Nombre.ShouldBe("Transferencia bancaria");
        _cobro.Cliente.ShouldBe(cliente);
        _cobro.Contacto.ShouldBe(contacto);
    }

    // Lo cambiaron en Clientes con la venta a medias: con el nombre de antes, la deuda quedaría en un cliente repetido.
    [Theory]
    [InlineData(null, "3225556677")]
    [InlineData("3110000000", "3110000000")]
    [InlineData("", "")]
    public void ClienteRenombrado_LaVentaSigueSiendoSuya(string? escrito, string esperado)
    {
        TablaSimulada.Conectar(_cobro.Clientes, () => _cobro.Cliente = string.Empty);
        var laura = _ventas.Opciones.Clientes[0];
        _cobro.Cliente = "laura";
        _cobro.Contacto = escrito ?? _cobro.Contacto;

        _cobro.MostrarOpciones(_ventas.Opciones with
        {
            Clientes = [laura with { Nombre = "Laura Gómez", Contacto = "3225556677" }],
        });

        _cobro.Cliente.ShouldBe("Laura Gómez");
        _cobro.Contacto.ShouldBe(esperado);
    }

    [Fact]
    public void ClienteRenombrado_NoPasaAlQueAhoraTieneSuNombre()
    {
        var laura = _ventas.Opciones.Clientes[0];
        _cobro.Cliente = "Laura";

        _cobro.MostrarOpciones(_ventas.Opciones with
        {
            Clientes = [new ClienteResumen(Guid.CreateVersion7(), "Laura", "3209999999"), laura with { Nombre = "Laura Gómez" }],
        });

        _cobro.Cliente.ShouldBe("Laura Gómez");
        _cobro.Contacto.ShouldBe("3001234567");
    }

    // Queda como un nombre escrito a mano. El contacto lo había puesto el programa y se fue con él; el escrito se conserva.
    [Theory]
    [InlineData(null, "")]
    [InlineData("3110000000", "3110000000")]
    public void ClienteEliminado_ConservaElNombre(string? escrito, string esperado)
    {
        _cobro.Cliente = "Laura";
        _cobro.Contacto = escrito ?? _cobro.Contacto;

        _cobro.MostrarOpciones(_ventas.Opciones with { Clientes = [] });

        _cobro.Cliente.ShouldBe("Laura");
        _cobro.Contacto.ShouldBe(esperado);
    }

    [Fact]
    public void MostrarOpciones_ConLoElegidoYaDesactivado_VuelveALaPrimera()
    {
        _cobro.CanalSeleccionado = VentasFalsas.WhatsApp;

        _cobro.MostrarOpciones(_ventas.Opciones with { Canales = [VentasFalsas.Tienda] });

        _cobro.CanalSeleccionado.ShouldBe(VentasFalsas.Tienda);
    }
}
