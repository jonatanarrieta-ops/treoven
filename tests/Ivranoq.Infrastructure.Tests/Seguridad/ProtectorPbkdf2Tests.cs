using Ivranoq.Domain.Seguridad;
using Ivranoq.Infrastructure.Seguridad;

namespace Ivranoq.Infrastructure.Tests.Seguridad;

public sealed class ProtectorPbkdf2Tests
{
    // Pocas iteraciones para que las pruebas sean rápidas.
    private readonly ProtectorPbkdf2 _protector = new(iteraciones: 1_000);

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Verificar_ElMismoSecreto_EsCorrecto()
    {
        var protegido = await _protector.ProtegerAsync("clave2026", Cancelacion);

        (await _protector.VerificarAsync("clave2026", protegido, Cancelacion)).ShouldBeTrue();
    }

    [Theory]
    [InlineData("clave2025")]
    [InlineData("CLAVE2026")]
    [InlineData("clave2026 ")]
    [InlineData("")]
    public async Task Verificar_OtroSecreto_EsIncorrecto(string otro)
    {
        var protegido = await _protector.ProtegerAsync("clave2026", Cancelacion);

        (await _protector.VerificarAsync(otro, protegido, Cancelacion)).ShouldBeFalse();
    }

    [Fact]
    public async Task Proteger_DosVeces_DaResultadosDistintosPorLaSal()
    {
        var primero = await _protector.ProtegerAsync("clave2026", Cancelacion);
        var segundo = await _protector.ProtegerAsync("clave2026", Cancelacion);

        primero.Sal.ShouldNotBe(segundo.Sal);
        primero.Hash.ShouldNotBe(segundo.Hash);
    }

    [Fact]
    public async Task Proteger_GuardaSalDe16BytesHashDe32YLasIteraciones()
    {
        var protegido = await _protector.ProtegerAsync("clave2026", Cancelacion);

        protegido.Sal.Length.ShouldBe(16);
        protegido.Hash.Length.ShouldBe(32);
        protegido.Iteraciones.ShouldBe(1_000);
    }

    [Fact]
    public async Task Verificar_UsaLasIteracionesConQueSeGuardo()
    {
        var protegido = await new ProtectorPbkdf2(iteraciones: 500).ProtegerAsync("clave2026", Cancelacion);

        (await _protector.VerificarAsync("clave2026", protegido, Cancelacion)).ShouldBeTrue();
    }

    [Fact]
    public async Task PorDefecto_UsaLasIteracionesRecomendadasPorOwasp()
    {
        var protegido = await new ProtectorPbkdf2().ProtegerAsync("clave2026", Cancelacion);

        protegido.Iteraciones.ShouldBe(600_000);
    }

    [Fact]
    public async Task Verificar_SecretoConHashAlterado_EsIncorrecto()
    {
        var protegido = await _protector.ProtegerAsync("clave2026", Cancelacion);
        byte[] hashAlterado = [.. protegido.Hash];
        hashAlterado[0] ^= 0xFF;

        var alterado = new SecretoProtegido(hashAlterado, protegido.Sal, protegido.Iteraciones);

        (await _protector.VerificarAsync("clave2026", alterado, Cancelacion)).ShouldBeFalse();
    }
}
