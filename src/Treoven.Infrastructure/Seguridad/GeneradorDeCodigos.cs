using System.Security.Cryptography;
using Treoven.Application.Seguridad;
using Treoven.Domain.Seguridad;

namespace Treoven.Infrastructure.Seguridad;

public sealed class GeneradorDeCodigos : IGeneradorDeCodigos
{
    public string GenerarCodigoRecuperacion() =>
        RandomNumberGenerator.GetString(CodigoRecuperacion.Alfabeto, CodigoRecuperacion.Longitud);
}
