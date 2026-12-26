using Treoven.Application.Configuracion;
using Treoven.Desktop.Asistente;
using Treoven.Domain.Configuracion;

namespace Treoven.Desktop.Tests.Asistente;

public sealed class AsistentePersonalizarTests : PruebasDelAsistente
{
    [Fact]
    public async Task Inicializar_PorPersonalizar_MarcaLaPaletaQueYaTeniaElNegocio()
    {
        _configuracion.Identidad = new IdentidadDelNegocio(Nombre, RutaDelLogo: null, Paleta.Vino);
        await _marca.CargarAsync();

        await _vm.InicializarAsync(EstadoDelAsistente.PorPersonalizar);

        _vm.Colores.Opciones.Single(o => o.EsActual).Paleta.ShouldBe(Paleta.Vino);
    }

    [Fact]
    public async Task LogoYColores_SoloMuestranElUltimoAviso()
    {
        await LlegarAsync(PasoDelAsistente.Identidad);

        await _vm.Logo.QuitarCommand.ExecuteAsync(null);
        await _vm.Colores.ElegirCommand.ExecuteAsync(_vm.Colores.Opciones[1]);

        _vm.Logo.Aviso.EstaVisible.ShouldBeFalse();
        _vm.Colores.Aviso.EstaVisible.ShouldBeTrue();

        await _vm.Logo.QuitarCommand.ExecuteAsync(null);

        _vm.Logo.Aviso.EstaVisible.ShouldBeTrue();
        _vm.Colores.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task Continuar_SinElegirTipoDeTienda_NoSePuede()
    {
        await LlegarAsync(PasoDelAsistente.TipoDeTienda);

        _vm.ContinuarCommand.CanExecute(null).ShouldBeFalse();

        _vm.TiendaElegida = _vm.Tiendas[0];

        _vm.ContinuarCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public void Tiendas_MuestranLasCategoriasDeCadaTipo()
    {
        _vm.Tiendas.Select(t => t.Tipo).ShouldBe(Enum.GetValues<TipoDeTienda>());
        _vm.Tiendas.Single(t => t.Tipo == TipoDeTienda.Calzado).Categorias
            .ShouldBe("Tenis, Zapatos, Sandalias, Botas, Medias");
    }

    [Fact]
    public async Task Terminar_ConReciboVacio_Termina()
    {
        await LlegarAsync(PasoDelAsistente.Recibo);
        _vm.Numero.ShouldBe(5);

        await ContinuarAsync();

        _termino.ShouldBeTrue();
        _asistente.TipoRecibido.ShouldBe(TipoDeTienda.RopaYCalzado);
        _asistente.ReciboRecibido!.Documento.ShouldBeNullOrEmpty();
    }

    [Fact]
    public async Task Terminar_ConRecibo_GuardaLoEscrito()
    {
        await LlegarAsync(PasoDelAsistente.Recibo);
        _vm.Recibo.Telefono = "3001112233";
        _vm.Recibo.EsMediaCarta = true;

        await ContinuarAsync();

        _asistente.ReciboRecibido!.Telefono.ShouldBe("3001112233");
        _asistente.ReciboRecibido.Formato.ShouldBe(FormatoDeRecibo.MediaCarta);
    }

    [Fact]
    public async Task Terminar_SiFalla_AvisaYNoCierra()
    {
        await LlegarAsync(PasoDelAsistente.Recibo);
        _asistente.ErrorAlTerminar = "El asistente ya se completó.";

        await ContinuarAsync();

        _termino.ShouldBeFalse();
        _vm.Paso.ShouldBe(PasoDelAsistente.Recibo);
        _vm.Aviso.Mensaje.ShouldBe("El asistente ya se completó.");
    }
}
