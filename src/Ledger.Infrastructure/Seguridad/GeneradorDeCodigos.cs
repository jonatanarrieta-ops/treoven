using System.Security.Cryptography;
using Ledger.Application.Seguridad;
using Ledger.Domain.Seguridad;

namespace Ledger.Infrastructure.Seguridad;

public sealed class GeneradorDeCodigos : IGeneradorDeCodigos
{
    public string GenerarCodigoRecuperacion() =>
        RandomNumberGenerator.GetString(CodigoRecuperacion.Alfabeto, CodigoRecuperacion.Longitud);
}
