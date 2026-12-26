using Ivranoq.Domain.Configuracion;

namespace Ivranoq.Domain.Tests.Configuracion;

public sealed class ConfiguracionNegocioTests
{
    [Fact]
    public void Crear_ConNombre_QuedaConPetroleoTirillaYAsistentePendiente()
    {
        var configuracion = ConfiguracionNegocio.Crear("Mi Negocio").Valor;

        configuracion.Paleta.ShouldBe(Paleta.Petroleo);
        configuracion.FormatoDelRecibo.ShouldBe(FormatoDeRecibo.Tirilla);
        configuracion.MensajeDelRecibo.ShouldBeNull();
        configuracion.AsistenteCompletado.ShouldBeFalse();
    }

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

        var resultado = configuracion.ActualizarDatos(
            " Mi Negocio Medellín ", Recibo(documento: " 900123456 ", telefono: "   ", mensaje: " Gracias "));

        resultado.EsExitoso.ShouldBeTrue();
        configuracion.NombreNegocio.ShouldBe("Mi Negocio Medellín");
        configuracion.Documento.ShouldBe("900123456");
        configuracion.Telefono.ShouldBeNull();
        configuracion.Direccion.ShouldBeNull();
        configuracion.MensajeDelRecibo.ShouldBe("Gracias");
    }

    [Fact]
    public void ActualizarDatos_ConUnDatoDemasiadoLargo_FallaYNoCambiaNada()
    {
        var configuracion = ConfiguracionNegocio.Crear("Mi Negocio").Valor;
        string telefonoLargo = new('3', ConfiguracionNegocio.LongitudMaximaTelefono + 1);

        var resultado = configuracion.ActualizarDatos("Otro nombre", Recibo(telefono: telefonoLargo));

        resultado.Error!.ShouldContain("teléfono");
        configuracion.NombreNegocio.ShouldBe("Mi Negocio");
        configuracion.Telefono.ShouldBeNull();
    }

    [Fact]
    public void ActualizarDatos_ConMensajeDe201Caracteres_FallaYNoCambiaNada()
    {
        var configuracion = ConfiguracionNegocio.Crear("Mi Negocio").Valor;
        string mensajeLargo = new('a', 201);

        var resultado = configuracion.ActualizarDatos(
            "Otro nombre", Recibo(mensaje: mensajeLargo, formato: FormatoDeRecibo.MediaCarta));

        resultado.Error!.ShouldContain("mensaje");
        configuracion.NombreNegocio.ShouldBe("Mi Negocio");
        configuracion.MensajeDelRecibo.ShouldBeNull();
        configuracion.FormatoDelRecibo.ShouldBe(FormatoDeRecibo.Tirilla);
    }

    [Fact]
    public void ActualizarDatos_ConFormatoQueNoExiste_Falla()
    {
        var configuracion = ConfiguracionNegocio.Crear("Mi Negocio").Valor;

        var resultado = configuracion.ActualizarDatos("Mi Negocio", Recibo(formato: (FormatoDeRecibo)9));

        resultado.EsExitoso.ShouldBeFalse();
        configuracion.FormatoDelRecibo.ShouldBe(FormatoDeRecibo.Tirilla);
    }

    [Fact]
    public void CambiarPaleta_QueNoExiste_FallaYConservaLaAnterior()
    {
        var configuracion = ConfiguracionNegocio.Crear("Mi Negocio").Valor;
        configuracion.CambiarPaleta(Paleta.Vino).EsExitoso.ShouldBeTrue();

        var resultado = configuracion.CambiarPaleta((Paleta)99);

        resultado.EsExitoso.ShouldBeFalse();
        configuracion.Paleta.ShouldBe(Paleta.Vino);
    }

    [Fact]
    public void CompletarAsistente_LoMarca()
    {
        var configuracion = ConfiguracionNegocio.Crear("Mi Negocio").Valor;

        configuracion.CompletarAsistente();

        configuracion.AsistenteCompletado.ShouldBeTrue();
    }

    private static DatosDelRecibo Recibo(
        string? documento = null,
        string? telefono = null,
        string? mensaje = null,
        FormatoDeRecibo formato = FormatoDeRecibo.Tirilla) =>
        new(documento, telefono, Direccion: null, mensaje, formato);
}
