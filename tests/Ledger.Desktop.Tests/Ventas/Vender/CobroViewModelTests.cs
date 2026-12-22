using System.Globalization;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Tests.Dobles;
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

        _cobro.Armar(Lineas).Error.ShouldBe(CobroViewModel.FechaNoEntendida);
        _cobro.Armar(Lineas).EsExitoso.ShouldBeTrue();
    }

    [Fact]
    public void ElegirClienteGuardado_ProponeSuContacto()
    {
        _cobro.Cliente = "laura";

        _cobro.Contacto.ShouldBe("3001234567");
    }

    // El contacto va escondido en "Más opciones": el de Laura no puede quedar guardado en otra persona.
    [Fact]
    public void CambiarDeCliente_RetiraElContactoPropuesto()
    {
        _cobro.Cliente = "Laura";

        _cobro.Cliente = "Laura Gómez";

        _cobro.Contacto.ShouldBeEmpty();
    }

    [Fact]
    public void CambiarDeCliente_ConservaElContactoEscritoAMano()
    {
        _cobro.Contacto = "3110000000";

        _cobro.Cliente = "Laura";
        _cobro.Cliente = "Pedro";

        _cobro.Contacto.ShouldBe("3110000000");
    }

    // La lista de la pantalla suelta lo elegido, y hasta el nombre escrito, cuando se vacía para recargarla.
    [Fact]
    public void MostrarOpciones_DeNuevo_ConservaLoElegido()
    {
        TablaSimulada.Conectar(_cobro.Canales, () => _cobro.CanalSeleccionado = null);
        TablaSimulada.Conectar(_cobro.MetodosPago, () => _cobro.MetodoSeleccionado = null);
        TablaSimulada.Conectar(_cobro.Clientes, () => _cobro.Cliente = string.Empty);
        _cobro.CanalSeleccionado = VentasFalsas.WhatsApp;
        _cobro.MetodoSeleccionado = _cobro.MetodosPago[1];
        _cobro.Cliente = "Laura";
        _cobro.Contacto = "otro";

        _cobro.MostrarOpciones(_ventas.Opciones with
        {
            MetodosPago = [new OpcionDeLista(VentasFalsas.Transferencia, "Transferencia bancaria")],
        });

        _cobro.CanalSeleccionado.ShouldBe(VentasFalsas.WhatsApp);
        _cobro.MetodoSeleccionado!.Nombre.ShouldBe("Transferencia bancaria");
        _cobro.Cliente.ShouldBe("Laura");
        _cobro.Contacto.ShouldBe("otro");
    }

    [Fact]
    public void MostrarOpciones_ConLoElegidoYaDesactivado_VuelveALaPrimera()
    {
        _cobro.CanalSeleccionado = VentasFalsas.WhatsApp;

        _cobro.MostrarOpciones(_ventas.Opciones with { Canales = [VentasFalsas.Tienda] });

        _cobro.CanalSeleccionado.ShouldBe(VentasFalsas.Tienda);
    }
}
