using Ledger.Application.Configuracion;
using Ledger.Desktop.Ajustes;
using Ledger.Desktop.Asistente;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ledger.Desktop.Tests.Asistente;

public sealed class AsistenteViewModelTests
{
    private const string Nombre = "Moda Urbana";
    private const string Clave = "Nueva-1234";

    private readonly ConfiguracionFalsa _configuracion = new();
    private readonly AccesoFalso _acceso = new();
    private readonly AsistenteFalso _asistente = new();
    private readonly MarcaDelNegocio _marca;
    private readonly AsistenteViewModel _vm;
    private bool _termino;

    public AsistenteViewModelTests()
    {
        _acceso.AlConfigurar = (nombre, _, _) =>
        {
            _configuracion.Identidad = _configuracion.Identidad with { NombreNegocio = nombre };
            return Task.FromResult(Resultado.Exito(AccesoFalso.CodigoGenerado));
        };
        _marca = new MarcaDelNegocio(_configuracion, new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance);
        _vm = new AsistenteViewModel(
            _acceso,
            _asistente,
            _marca,
            new LogoViewModel(_marca, new DialogosFalsos()),
            new ColoresViewModel(_marca),
            new DatosDelReciboViewModel());
        _vm.Terminado += (_, _) => _termino = true;
    }

    [Fact]
    public async Task Inicializar_SinEmpezar_VaAlNombre()
    {
        await _vm.InicializarAsync(EstadoDelAsistente.SinEmpezar);

        _vm.Paso.ShouldBe(PasoDelAsistente.Negocio);
        _vm.Numero.ShouldBe(1);
    }

    [Fact]
    public async Task Inicializar_PorPersonalizar_VaALogoYColores()
    {
        await _vm.InicializarAsync(EstadoDelAsistente.PorPersonalizar);

        _vm.Paso.ShouldBe(PasoDelAsistente.Identidad);
        _vm.Numero.ShouldBe(3);
    }

    [Fact]
    public async Task Inicializar_PorPersonalizar_MarcaLaPaletaQueYaTeniaElNegocio()
    {
        _configuracion.Identidad = new IdentidadDelNegocio(Nombre, RutaDelLogo: null, Paleta.Vino);
        await _marca.CargarAsync();

        await _vm.InicializarAsync(EstadoDelAsistente.PorPersonalizar);

        _vm.Colores.Opciones.Single(o => o.EsActual).Paleta.ShouldBe(Paleta.Vino);
    }

    [Fact]
    public async Task Continuar_SinNombre_AvisaYNoAvanza()
    {
        await _vm.InicializarAsync(EstadoDelAsistente.SinEmpezar);
        _vm.NombreNegocio = "   ";

        await ContinuarAsync();

        _vm.Paso.ShouldBe(PasoDelAsistente.Negocio);
        _vm.Aviso.EstaVisible.ShouldBeTrue();
        _vm.Aviso.Mensaje.ShouldBe("Escriba el nombre del negocio.");
    }

    [Fact]
    public async Task Continuar_ConContrasenaValida_MuestraElCodigoYLimpiaLosCampos()
    {
        await LlegarAsync(PasoDelAsistente.Contrasena);
        _vm.Numero.ShouldBe(2);

        await CrearContrasenaAsync();

        _vm.Paso.ShouldBe(PasoDelAsistente.Codigo);
        _vm.Numero.ShouldBe(2);
        _vm.Codigo.ShouldBe(AccesoFalso.CodigoGenerado);
        _vm.Contrasena.ShouldBeEmpty();
        _vm.Confirmacion.ShouldBeEmpty();
    }

    [Fact]
    public async Task Continuar_ConContrasenaQueNoSirve_AvisaYNoAvanza()
    {
        await LlegarAsync(PasoDelAsistente.Contrasena);
        _acceso.AlConfigurar = (_, _, _) => Task.FromResult(Resultado.Fallo<string>("La confirmación no coincide."));

        await CrearContrasenaAsync();

        _vm.Paso.ShouldBe(PasoDelAsistente.Contrasena);
        _vm.Aviso.Mensaje.ShouldBe("La confirmación no coincide.");
        _vm.Codigo.ShouldBeEmpty();
    }

    [Fact]
    public async Task Continuar_MientrasSeCreaLaContrasena_NoSePuedeRepetirNiVolver()
    {
        await LlegarAsync(PasoDelAsistente.Contrasena);
        var respuesta = new TaskCompletionSource<Resultado<string>>();
        _acceso.AlConfigurar = (_, _, _) => respuesta.Task;

        var enCurso = CrearContrasenaAsync();

        _vm.ContinuarCommand.CanExecute(null).ShouldBeFalse();
        _vm.VolverCommand.CanExecute(null).ShouldBeFalse();

        respuesta.SetResult(Resultado.Exito(AccesoFalso.CodigoGenerado));
        await enCurso;

        _vm.Paso.ShouldBe(PasoDelAsistente.Codigo);
    }

    [Fact]
    public async Task Continuar_SinAnotarElCodigo_NoSePuede()
    {
        await LlegarAsync(PasoDelAsistente.Codigo);

        _vm.ContinuarCommand.CanExecute(null).ShouldBeFalse();

        _vm.CodigoAnotado = true;

        _vm.ContinuarCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task Continuar_ConElCodigoAnotado_LoOlvida()
    {
        await LlegarAsync(PasoDelAsistente.Identidad);

        _vm.Codigo.ShouldBeEmpty();
        _vm.CodigoAnotado.ShouldBeFalse();
    }

    [Fact]
    public async Task AdvertenciaAlCerrar_SoloConElCodigoSinAnotar()
    {
        await LlegarAsync(PasoDelAsistente.Contrasena);
        _vm.AdvertenciaAlCerrar.ShouldBeNull();

        await CrearContrasenaAsync();
        _vm.AdvertenciaAlCerrar.ShouldBe(
            "Todavía no ha anotado el código de recuperación y no se volverá a mostrar. Si cierra, podrá generar otro " +
            "en Ajustes, en Seguridad.");

        _vm.CodigoAnotado = true;
        _vm.AdvertenciaAlCerrar.ShouldBeNull();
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

    // Si la marca no se puede leer, el código ya tiene que estar en pantalla: no se vuelve a mostrar.
    [Fact]
    public async Task CrearContrasena_SiFallaLaCargaDeLaMarca_IgualMuestraElCodigo()
    {
        await LlegarAsync(PasoDelAsistente.Contrasena);
        _acceso.AlConfigurar = (_, _, _) =>
        {
            _configuracion.Identidad = null!;
            return Task.FromResult(Resultado.Exito(AccesoFalso.CodigoGenerado));
        };

        await Should.ThrowAsync<NullReferenceException>(CrearContrasenaAsync);

        _vm.Paso.ShouldBe(PasoDelAsistente.Codigo);
        _vm.Codigo.ShouldBe(AccesoFalso.CodigoGenerado);
    }

    [Fact]
    public async Task CrearContrasena_CargaLaMarca()
    {
        await LlegarAsync(PasoDelAsistente.Codigo);

        _marca.Nombre.ShouldBe(Nombre);

        await LlegarAsync(PasoDelAsistente.Identidad);

        _marca.Iniciales.ShouldBe("MU");
    }

    [Theory]
    [InlineData(PasoDelAsistente.Negocio)]
    [InlineData(PasoDelAsistente.Codigo)]
    public async Task Volver_AlPrincipioOConElCodigo_NoSePuede(PasoDelAsistente paso)
    {
        await LlegarAsync(paso);

        _vm.VolverCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task Volver_DesdeLogoYColores_NoSePuede()
    {
        await LlegarAsync(PasoDelAsistente.Identidad);

        _vm.VolverCommand.CanExecute(null).ShouldBeFalse();
    }

    [Theory]
    [InlineData(PasoDelAsistente.Contrasena, PasoDelAsistente.Negocio)]
    [InlineData(PasoDelAsistente.TipoDeTienda, PasoDelAsistente.Identidad)]
    [InlineData(PasoDelAsistente.Recibo, PasoDelAsistente.TipoDeTienda)]
    public async Task Volver_VaAlPasoAnterior(PasoDelAsistente desde, PasoDelAsistente hasta)
    {
        await LlegarAsync(desde);

        _vm.VolverCommand.CanExecute(null).ShouldBeTrue();
        _vm.VolverCommand.Execute(null);

        _vm.Paso.ShouldBe(hasta);
    }

    [Fact]
    public async Task Volver_DesdeLaContrasena_OlvidaLoEscrito()
    {
        await LlegarAsync(PasoDelAsistente.Contrasena);
        _vm.Contrasena = Clave;
        _vm.Confirmacion = Clave;

        _vm.VolverCommand.Execute(null);

        _vm.Contrasena.ShouldBeEmpty();
        _vm.Confirmacion.ShouldBeEmpty();
        _vm.NombreNegocio.ShouldBe(Nombre);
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

    [Fact]
    public async Task Pasos_SenalanLosHechosElActualYLosPendientes()
    {
        await LlegarAsync(PasoDelAsistente.Identidad);

        _vm.Pasos.Select(p => p.Estado).ShouldBe(
        [
            EstadoDelPaso.Hecho, EstadoDelPaso.Hecho, EstadoDelPaso.Actual, EstadoDelPaso.Pendiente,
            EstadoDelPaso.Pendiente,
        ]);
    }

    private Task ContinuarAsync() => _vm.ContinuarCommand.ExecuteAsync(null);

    private Task CrearContrasenaAsync()
    {
        _vm.Contrasena = Clave;
        _vm.Confirmacion = Clave;
        return ContinuarAsync();
    }

    // Recorre el asistente como lo haría una persona, desde el nombre hasta el paso pedido.
    private async Task LlegarAsync(PasoDelAsistente destino)
    {
        await _vm.InicializarAsync(EstadoDelAsistente.SinEmpezar);
        _vm.NombreNegocio = Nombre;
        while (_vm.Paso != destino)
        {
            switch (_vm.Paso)
            {
                case PasoDelAsistente.Contrasena:
                    await CrearContrasenaAsync();
                    continue;
                case PasoDelAsistente.Codigo:
                    _vm.CodigoAnotado = true;
                    break;
                case PasoDelAsistente.TipoDeTienda:
                    _vm.TiendaElegida = _vm.Tiendas.Single(t => t.Tipo == TipoDeTienda.RopaYCalzado);
                    break;
            }

            await ContinuarAsync();
        }
    }
}
