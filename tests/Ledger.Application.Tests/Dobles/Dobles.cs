using System.Security.Cryptography;
using System.Text;
using Ledger.Application.Configuracion;
using Ledger.Application.Seguridad;
using Ledger.Domain.Configuracion;
using Ledger.Domain.Seguridad;

namespace Ledger.Application.Tests.Dobles;

internal sealed class RepositorioEnMemoria : IAccesoRepository, IConfiguracionNegocioRepository
{
    public Acceso? Acceso { get; private set; }

    public ConfiguracionNegocio? Configuracion { get; set; }

    public int Actualizaciones { get; private set; }

    public Task<bool> ExisteAsync(CancellationToken cancellationToken) => Task.FromResult(Acceso is not null);

    public Task<Acceso?> ObtenerAsync(CancellationToken cancellationToken) => Task.FromResult(Acceso);

    public Task ActualizarAsync(Acceso acceso, CancellationToken cancellationToken)
    {
        Acceso = acceso;
        Actualizaciones++;
        return Task.CompletedTask;
    }

    public Task CrearPrimerUsoAsync(
        Acceso acceso, ConfiguracionNegocio configuracion, CancellationToken cancellationToken)
    {
        Acceso = acceso;
        Configuracion = configuracion;
        return Task.CompletedTask;
    }

    Task<ConfiguracionNegocio?> IConfiguracionNegocioRepository.ObtenerAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Configuracion);

    public Task ActualizarAsync(ConfiguracionNegocio configuracion, CancellationToken cancellationToken)
    {
        Configuracion = configuracion;
        Actualizaciones++;
        return Task.CompletedTask;
    }
}

// SHA-256 simple para que las pruebas sean rápidas; PBKDF2 se prueba en Infrastructure.Tests.
internal sealed class ProtectorRapido : IProtectorDeSecretos
{
    public Task<SecretoProtegido> ProtegerAsync(string secreto, CancellationToken cancellationToken)
    {
        byte[] sal = RandomNumberGenerator.GetBytes(16);
        return Task.FromResult(new SecretoProtegido(Derivar(secreto, sal), sal, 1));
    }

    public Task<bool> VerificarAsync(string secreto, SecretoProtegido protegido, CancellationToken cancellationToken) =>
        Task.FromResult(Derivar(secreto, protegido.Sal).AsSpan().SequenceEqual(protegido.Hash));

    private static byte[] Derivar(string secreto, byte[] sal) =>
        SHA256.HashData([.. sal, .. Encoding.UTF8.GetBytes(secreto)]);
}

internal sealed class GeneradorPredecible(params string[] codigos) : IGeneradorDeCodigos
{
    private readonly Queue<string> _codigos = new(codigos);

    public string GenerarCodigoRecuperacion() => _codigos.Dequeue();
}
