using System.Security.Cryptography;
using Ivranoq.Application.Seguridad;
using Ivranoq.Domain.Seguridad;

namespace Ivranoq.Infrastructure.Seguridad;

public sealed class GeneradorDeCodigos : IGeneradorDeCodigos
{
    public string GenerarCodigoRecuperacion() =>
        RandomNumberGenerator.GetString(CodigoRecuperacion.Alfabeto, CodigoRecuperacion.Longitud);
}
