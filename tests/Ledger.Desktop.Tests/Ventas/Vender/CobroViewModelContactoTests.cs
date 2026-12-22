using Ledger.Application.Ventas;
using Ledger.Desktop.Ventas.Vender;

namespace Ledger.Desktop.Tests.Ventas.Vender;

// De quién es el contacto que se ve mientras se escribe el nombre del cliente.
public sealed class CobroViewModelContactoTests
{
    private readonly VentasFalsas _ventas = new();
    private readonly CobroViewModel _cobro = new();

    public CobroViewModelContactoTests() => _cobro.MostrarOpciones(_ventas.Opciones);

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

    // Escrito antes de elegir a nadie: no puede reemplazar el de un cliente guardado, ni ponérselo a quien no tiene.
    [Theory]
    [InlineData("Laura", "3001234567")]
    [InlineData("Sofía", "")]
    public void ElegirClienteGuardado_MuestraSuContactoAunqueYaHubieraUnoEscrito(string guardado, string esperado)
    {
        _cobro.MostrarOpciones(_ventas.Opciones with
        {
            Clientes = [.. _ventas.Opciones.Clientes, new ClienteResumen(Guid.CreateVersion7(), "Sofía", null)],
        });
        _cobro.Contacto = "3110000000";

        _cobro.Cliente = guardado;
        _cobro.Contacto.ShouldBe(esperado);

        _cobro.Cliente = "Pedro";
        _cobro.Contacto.ShouldBe("3110000000");
    }

    // Al escribir un nombre nuevo se pasa por el de clientes guardados: la lista lo completa sola.
    [Theory]
    [InlineData("L", "Laura", "Laura ", "Laura G", "Laura Gómez")]
    [InlineData("Laura", "Lu", "Luisa")]
    public void ContactoAntesQueElNombre_SirveParaUnClienteNuevo(params string[] escritos)
    {
        _cobro.Contacto = "3110000000";

        foreach (string escrito in escritos)
        {
            _cobro.Cliente = escrito;
        }

        _cobro.Contacto.ShouldBe("3110000000");
    }

    [Theory]
    [InlineData("Laura", "Pedro", "")]
    [InlineData("Pedro", "Laura", "3001234567")]
    [InlineData("Laura", "Marta", "3209999999")]
    [InlineData("Laura", "", "")]
    public void CambiarDeCliente_NoLeLlevaElContactoCorregidoDelAnterior(string anterior, string siguiente, string esperado)
    {
        _cobro.MostrarOpciones(_ventas.Opciones with
        {
            Clientes = [.. _ventas.Opciones.Clientes, new ClienteResumen(Guid.CreateVersion7(), "Marta", "3209999999")],
        });
        _cobro.Cliente = anterior;
        _cobro.Contacto = "3110000000";

        for (int i = 1; i <= siguiente.Length; i++)
        {
            _cobro.Cliente = siguiente[..i];
        }

        _cobro.Cliente = siguiente;

        _cobro.Contacto.ShouldBe(esperado);
    }

    [Fact]
    public void TerminarDeEscribirUnNombreNuevo_ConservaSuContacto()
    {
        _cobro.Cliente = "Pedro";
        _cobro.Contacto = "3110000000";

        _cobro.Cliente = "Pedro Pérez";

        _cobro.Contacto.ShouldBe("3110000000");
    }

    // "Pedro Pérez" ya existe: el de otro Pedro se guardaría en su ficha.
    [Theory]
    [InlineData(null)]
    [InlineData("3209999999")]
    public void ElegirUnGuardadoCuyoNombreEmpiezaIgual_NoSeLlevaElDelNuevo(string? guardado)
    {
        _cobro.MostrarOpciones(_ventas.Opciones with
        {
            Clientes = [.. _ventas.Opciones.Clientes, new ClienteResumen(Guid.CreateVersion7(), "Pedro Pérez", guardado)],
        });
        _cobro.Cliente = "Pedro";
        _cobro.Contacto = "3110000000";

        _cobro.Cliente = "Pedro Pérez";
        _cobro.Contacto.ShouldBe(guardado ?? string.Empty);

        // Si solo se pasó por él al escribir un nombre más largo, el contacto vuelve.
        _cobro.Cliente = "Pedro Pérez Gómez";
        _cobro.Contacto.ShouldBe("3110000000");
    }

    [Fact]
    public void ContactoCorregidoDeUnGuardado_SeDescartaAlCambiarElNombre()
    {
        _cobro.Cliente = "Laura";
        _cobro.Contacto = "3110000000";

        _cobro.Cliente = "Laur";
        _cobro.Contacto.ShouldBeEmpty();

        _cobro.Cliente = "Laura";
        _cobro.Contacto.ShouldBe("3001234567");
    }
}
