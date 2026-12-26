using Microsoft.Extensions.Logging.Abstractions;
using Treoven.Application.Configuracion;
using Treoven.Desktop.Ajustes;
using Treoven.Desktop.Common;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Domain.Common;
using Treoven.Domain.Configuracion;

namespace Treoven.Desktop.Tests.Ajustes;

public sealed class NegocioViewModelTests
{
    private readonly RepositorioEnMemoria _repositorio = new();
    private readonly MarcaDelNegocio _marca;
    private readonly NegocioViewModel _vm;

    public NegocioViewModelTests()
    {
        var servicio = new ServicioDeConfiguracion(_repositorio, new SinLogos());
        _marca = new MarcaDelNegocio(servicio, new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance);
        _vm = new NegocioViewModel(
            servicio, _marca, new LogoViewModel(_marca, new DialogosFalsos()), new DatosDelReciboViewModel());
    }

    [Fact]
    public async Task Guardar_ActualizaElNombreEnElMenu()
    {
        await _marca.CargarAsync();
        await _vm.CargarAsync();
        _vm.NombreNegocio = "Calzado del Centro";

        await _vm.GuardarCommand.ExecuteAsync(null);

        _marca.Nombre.ShouldBe("Calzado del Centro");
        _vm.Aviso.Mensaje.ShouldBe("Datos del negocio guardados.");
    }

    [Fact]
    public async Task Guardar_SinNombre_AvisaYNoCambiaNada()
    {
        await _marca.CargarAsync();
        await _vm.CargarAsync();
        _vm.NombreNegocio = " ";
        _vm.Recibo.Telefono = "300 000 0000";

        await _vm.GuardarCommand.ExecuteAsync(null);

        _vm.Aviso.Mensaje.ShouldBe("Escriba el nombre del negocio.");
        _marca.Nombre.ShouldBe("Moda Urbana");
        _repositorio.Configuracion.NombreNegocio.ShouldBe("Moda Urbana");
        _repositorio.Configuracion.Telefono.ShouldBeNull();
        _vm.Recibo.Telefono.ShouldBe("300 000 0000");
    }

    [Fact]
    public async Task Guardar_ConservaMensajeYFormato()
    {
        _repositorio.Configuracion.ActualizarDatos(
            "Moda Urbana", new DatosDelRecibo("900123", "310", "Calle 1", "Gracias por su compra", FormatoDeRecibo.MediaCarta));
        await _vm.CargarAsync();
        _vm.Recibo.EsMediaCarta.ShouldBeTrue();
        _vm.Recibo.Telefono = "320";

        await _vm.GuardarCommand.ExecuteAsync(null);

        var esperado = new DatosDelRecibo("900123", "320", "Calle 1", "Gracias por su compra", FormatoDeRecibo.MediaCarta);
        _vm.Recibo.Leer().ShouldBe(esperado);
        var guardada = _repositorio.Configuracion;
        new DatosDelRecibo(
            guardada.Documento, guardada.Telefono, guardada.Direccion, guardada.MensajeDelRecibo, guardada.FormatoDelRecibo)
            .ShouldBe(esperado);
    }

    [Fact]
    public async Task Guardar_CambiaMensajeYFormato()
    {
        await _vm.CargarAsync();
        _vm.Recibo.EsTirilla.ShouldBeTrue();
        _vm.Recibo.Mensaje = "Cambios con este recibo";
        _vm.Recibo.EsMediaCarta = true;

        await _vm.GuardarCommand.ExecuteAsync(null);

        _repositorio.Configuracion.MensajeDelRecibo.ShouldBe("Cambios con este recibo");
        _repositorio.Configuracion.FormatoDelRecibo.ShouldBe(FormatoDeRecibo.MediaCarta);
    }

    [Fact]
    public void Derechos_DiceElTitularDelPrograma() =>
        _vm.Derechos.ShouldBe("© 2026 Jonatan David Arrieta Escobar");

    [Fact]
    public void Licencia_DiceCualEsYComoEscribirAlAutor() =>
        _vm.Licencia.ShouldBe("Código abierto, licencia MIT. Contacto: jonatanarrietaescobar@gmail.com");

    private sealed class RepositorioEnMemoria : IConfiguracionNegocioRepository
    {
        public ConfiguracionNegocio Configuracion { get; private set; } = ConfiguracionNegocio.Crear("Moda Urbana").Valor;

        public Task<ConfiguracionNegocio?> ObtenerAsync(CancellationToken cancellationToken) =>
            Task.FromResult<ConfiguracionNegocio?>(Configuracion);

        public Task ActualizarAsync(ConfiguracionNegocio configuracion, CancellationToken cancellationToken)
        {
            Configuracion = configuracion;
            return Task.CompletedTask;
        }
    }

    private sealed class SinLogos : IAlmacenDeLogo
    {
        public Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public string Ruta(string nombre) => throw new NotSupportedException();

        public void Eliminar(string nombre) => throw new NotSupportedException();
    }
}
