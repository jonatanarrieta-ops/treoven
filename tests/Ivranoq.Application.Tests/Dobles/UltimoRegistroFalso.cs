using Ivranoq.Application.Common;

namespace Ivranoq.Application.Tests.Dobles;

internal sealed class UltimoRegistroFalso : IConsultaDelUltimoRegistro
{
    public DateTime? Momento { get; set; }

    public Task<DateTime?> LeerAsync(CancellationToken cancellationToken = default) => Task.FromResult(Momento);
}
