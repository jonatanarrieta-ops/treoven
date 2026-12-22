using Ledger.Application.Configuracion;
using Ledger.Application.Tests.Dobles;
using Ledger.Domain.Configuracion;

namespace Ledger.Application.Tests.Configuracion;

public sealed class ServicioDeAsistenteTests
{
    private static readonly DatosDelRecibo Recibo =
        new("900123456", "3001234567", "Calle 10 # 20-30", "Gracias por su compra", FormatoDeRecibo.MediaCarta);

    private readonly RepositorioEnMemoria _repositorio = new()
    {
        Configuracion = ConfiguracionNegocio.Crear("Mi Negocio").Valor,
    };

    private readonly CategoriasEnMemoria _categorias = new();
    private readonly ServicioDeAsistente _servicio;

    public ServicioDeAsistenteTests() => _servicio = new ServicioDeAsistente(_repositorio, _categorias, _categorias);

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ObtenerEstado_SinConfiguracion_DaSinEmpezar()
    {
        _repositorio.Configuracion = null;

        (await _servicio.ObtenerEstadoAsync(Cancelacion)).ShouldBe(EstadoDelAsistente.SinEmpezar);
    }

    [Fact]
    public async Task ObtenerEstado_ConConfiguracion_DaPorPersonalizar() =>
        (await _servicio.ObtenerEstadoAsync(Cancelacion)).ShouldBe(EstadoDelAsistente.PorPersonalizar);

    [Fact]
    public async Task ObtenerEstado_TrasTerminar_DaCompletado()
    {
        await _servicio.TerminarAsync(TipoDeTienda.General, Recibo, Cancelacion);

        (await _servicio.ObtenerEstadoAsync(Cancelacion)).ShouldBe(EstadoDelAsistente.Completado);
    }

    [Fact]
    public async Task Terminar_CreaLasCategoriasEnOrdenYGuardaElRecibo()
    {
        (await _servicio.TerminarAsync(TipoDeTienda.Calzado, Recibo, Cancelacion)).EsExitoso.ShouldBeTrue();

        _categorias.Guardadas.Select(c => c.Nombre).ShouldBe(["Tenis", "Zapatos", "Sandalias", "Botas", "Medias"]);
        _categorias.Guardadas.Select(c => c.Orden).ShouldBe([1, 2, 3, 4, 5]);
        // Lo que llegó al repositorio en el momento de guardar: es lo único que queda en la base.
        _categorias.Recibido.ShouldBe(new Guardado("Mi Negocio", Recibo, AsistenteCompletado: true));
    }

    [Fact]
    public async Task Terminar_ConReciboInvalido_NoCreaCategorias()
    {
        var recibo = Recibo with { Documento = new string('9', ConfiguracionNegocio.LongitudMaximaDocumento + 1) };

        var resultado = await _servicio.TerminarAsync(TipoDeTienda.Ropa, recibo, Cancelacion);

        resultado.EsExitoso.ShouldBeFalse();
        _categorias.Recibido.ShouldBeNull();
        _repositorio.Configuracion!.AsistenteCompletado.ShouldBeFalse();
    }

    [Fact]
    public async Task Terminar_DosVeces_LaSegundaFalla()
    {
        await _servicio.TerminarAsync(TipoDeTienda.Ropa, Recibo, Cancelacion);

        var resultado = await _servicio.TerminarAsync(TipoDeTienda.Calzado, Recibo, Cancelacion);

        resultado.Error.ShouldBe("El asistente ya se completó.");
        _categorias.Guardadas.Count.ShouldBe(8);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Terminar_SiYaExisteUnaIgual_NoLaDuplica(bool activa)
    {
        var existente = new Categoria("sueteres", 3);
        if (!activa)
        {
            existente.Desactivar();
        }

        _categorias.Guardadas.Add(existente);

        await _servicio.TerminarAsync(TipoDeTienda.Ropa, Recibo, Cancelacion);

        _categorias.Guardadas.Select(c => c.Nombre).ShouldBe(
            ["sueteres", "Camisetas", "Jeans", "Bermudas", "Vestidos", "Ropa interior", "Gorras", "Accesorios"]);
        _categorias.Guardadas.Select(c => c.Orden).ShouldBe([3, 4, 5, 6, 7, 8, 9, 10]);
    }

    private sealed record Guardado(string NombreNegocio, DatosDelRecibo Recibo, bool AsistenteCompletado);

    private sealed class CategoriasEnMemoria : IListasRepository, IAsistenteRepository
    {
        public List<Categoria> Guardadas { get; } = [];

        public Guardado? Recibido { get; private set; }

        public Task<IReadOnlyList<ElementoDeLista>> ListarAsync(TipoDeLista tipo, CancellationToken cancellationToken)
        {
            tipo.ShouldBe(TipoDeLista.Categorias);
            return Task.FromResult<IReadOnlyList<ElementoDeLista>>(
                [.. Guardadas.Select(c => new ElementoDeLista(c.Id, c.Nombre, c.Activo, false, c.Orden, Usos: 0))]);
        }

        public Task TerminarAsync(
            ConfiguracionNegocio configuracion, IReadOnlyList<Categoria> nuevas, CancellationToken cancellationToken)
        {
            Recibido = new Guardado(
                configuracion.NombreNegocio,
                new DatosDelRecibo(
                    configuracion.Documento,
                    configuracion.Telefono,
                    configuracion.Direccion,
                    configuracion.MensajeDelRecibo,
                    configuracion.FormatoDelRecibo),
                configuracion.AsistenteCompletado);
            Guardadas.AddRange(nuevas);
            return Task.CompletedTask;
        }

        public Task<ElementoDeCatalogo?> ObtenerAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task AgregarAsync(ElementoDeCatalogo elemento, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task ActualizarAsync(IEnumerable<ElementoDeCatalogo> elementos, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task EliminarAsync(ElementoDeCatalogo elemento, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
