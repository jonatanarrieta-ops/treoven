using Ivranoq.Desktop.Seguridad;
using Ivranoq.Desktop.Tests.Dobles;

namespace Ivranoq.Desktop.Tests.Seguridad;

public sealed class VentanaAccesoViewModelTests
{
    private const string Clave = "Nueva-1234";

    private readonly VentanaAccesoViewModel _vm = new(new AccesoFalso());

    [Theory]
    [InlineData("Otra-1234", 0)]
    [InlineData("", 0)]
    [InlineData(AccesoFalso.Correcta, 1)]
    public async Task IniciarSesion_SoloDejaEntrarConLaContrasenaCorrecta(string escrita, int entradas)
    {
        int entro = 0;
        _vm.AccesoConcedido += (_, _) => entro++;
        _vm.Contrasena = escrita;

        await _vm.IniciarSesionCommand.ExecuteAsync(null);

        entro.ShouldBe(entradas);
        _vm.Contrasena.ShouldBeEmpty();
        _vm.Aviso.EstaVisible.ShouldBe(entradas == 0);
        _vm.Aviso.Mensaje.ShouldBe(entradas == 0 ? "La contraseña no es correcta." : string.Empty);
    }

    [Fact]
    public async Task Recuperar_MuestraElCodigoNuevoYLimpiaLosCampos()
    {
        bool entro = false;
        _vm.AccesoConcedido += (_, _) => entro = true;
        EscribirRecuperacion(AccesoFalso.CodigoAnterior);

        await _vm.RecuperarCommand.ExecuteAsync(null);

        _vm.Paso.ShouldBe(PasoDeAcceso.MostrarCodigo);
        _vm.CodigoMostrado.ShouldBe(AccesoFalso.CodigoGenerado);
        _vm.Aviso.Mensaje.ShouldBe("Su contraseña cambió. El código anterior ya no sirve: anote este nuevo.");
        ComprobarCamposVacios();
        _vm.EntrarCommand.CanExecute(null).ShouldBeFalse();

        _vm.CodigoAnotado = true;
        _vm.EntrarCommand.Execute(null);

        entro.ShouldBeTrue();
        _vm.CodigoMostrado.ShouldBeEmpty();
    }

    [Fact]
    public async Task Recuperar_ConOtroCodigo_AvisaYNoAvanza()
    {
        EscribirRecuperacion("OTRO");

        await _vm.RecuperarCommand.ExecuteAsync(null);

        _vm.Paso.ShouldBe(PasoDeAcceso.Recuperar);
        _vm.Aviso.Mensaje.ShouldBe("El código no es correcto.");
        _vm.CodigoMostrado.ShouldBeEmpty();
    }

    [Fact]
    public void Volver_LimpiaLosCampos()
    {
        EscribirRecuperacion(AccesoFalso.CodigoAnterior);

        _vm.VolverCommand.Execute(null);

        _vm.Paso.ShouldBe(PasoDeAcceso.IniciarSesion);
        ComprobarCamposVacios();
    }

    private void EscribirRecuperacion(string codigo)
    {
        _vm.OlvideContrasenaCommand.Execute(null);
        _vm.CodigoEscrito = codigo;
        _vm.Contrasena = Clave;
        _vm.Confirmacion = Clave;
    }

    private void ComprobarCamposVacios()
    {
        _vm.CodigoEscrito.ShouldBeEmpty();
        _vm.Contrasena.ShouldBeEmpty();
        _vm.Confirmacion.ShouldBeEmpty();
    }
}
