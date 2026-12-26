using Treoven.Application.Configuracion;
using Treoven.Domain.Common;
using Treoven.Domain.Configuracion;

namespace Treoven.Desktop.Tests.Dobles;

internal sealed class AsistenteFalso : IServicioDeAsistente
{
    public string? ErrorAlTerminar { get; set; }

    public TipoDeTienda? TipoRecibido { get; private set; }

    public DatosDelRecibo? ReciboRecibido { get; private set; }

    public Task<EstadoDelAsistente> ObtenerEstadoAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<Resultado> TerminarAsync(
        TipoDeTienda tipo, DatosDelRecibo recibo, CancellationToken cancellationToken = default)
    {
        TipoRecibido = tipo;
        ReciboRecibido = recibo;
        return Task.FromResult(ErrorAlTerminar is null ? Resultado.Exito() : Resultado.Fallo(ErrorAlTerminar));
    }
}
