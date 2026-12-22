using Ledger.Desktop.Seguridad;
using Ledger.Desktop.Tests.Dobles;

namespace Ledger.Desktop.Tests.Seguridad;

public sealed class VentanaAccesoViewModelTests
{
    private const string Clave = "Nueva-1234";

    private readonly VentanaAccesoViewModel _vm = new(new AccesoFalso());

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
