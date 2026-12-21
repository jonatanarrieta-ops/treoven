using Ledger.Domain.Configuracion;

namespace Ledger.Domain.Tests.Configuracion;

public sealed class ConfiguracionNegocioTests
{
    [Fact]
    public void Crear_ConNombre_QuedaSinDatosOpcionales()
    {
        var configuracion = ConfiguracionNegocio.Crear("  Mi Negocio ").Valor;

        configuracion.NombreNegocio.ShouldBe("Mi Negocio");
        configuracion.Documento.ShouldBeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_SinNombre_Falla(string? nombre)
    {
        var resultado = ConfiguracionNegocio.Crear(nombre);

        resultado.EsExitoso.ShouldBeFalse();
        resultado.Error.ShouldBe("Escriba el nombre del negocio.");
    }

    [Fact]
    public void ActualizarDatos_LimpiaEspaciosYDejaVaciosComoNulos()
    {
        var configuracion = ConfiguracionNegocio.Crear("Mi Negocio").Valor;

        var resultado = configuracion.ActualizarDatos(" Mi Negocio Medellín ", " 900123456 ", "   ", null);

        resultado.EsExitoso.ShouldBeTrue();
        configuracion.NombreNegocio.ShouldBe("Mi Negocio Medellín");
        configuracion.Documento.ShouldBe("900123456");
        configuracion.Telefono.ShouldBeNull();
        configuracion.Direccion.ShouldBeNull();
    }

    [Fact]
    public void ActualizarDatos_ConUnDatoDemasiadoLargo_FallaYNoCambiaNada()
    {
        var configuracion = ConfiguracionNegocio.Crear("Mi Negocio").Valor;
        string telefonoLargo = new('3', ConfiguracionNegocio.LongitudMaximaTelefono + 1);

        var resultado = configuracion.ActualizarDatos("Otro nombre", null, telefonoLargo, null);

        resultado.Error!.ShouldContain("teléfono");
        configuracion.NombreNegocio.ShouldBe("Mi Negocio");
        configuracion.Telefono.ShouldBeNull();
    }
}
