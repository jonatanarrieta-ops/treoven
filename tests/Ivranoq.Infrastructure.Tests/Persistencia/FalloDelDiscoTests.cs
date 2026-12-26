using Ivranoq.Domain.Configuracion;
using Ivranoq.Infrastructure.Persistencia;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Ivranoq.Infrastructure.Tests.Persistencia;

public sealed class FalloDelDiscoTests
{
    private const int DiscoLleno = 13;
    private const int BaseDanada = 11;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GuardarConElDiscoLleno_SeReconoceYNoQuedaNada()
    {
        await using var baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        await using (var contexto = baseDeDatos.NuevoContexto())
        {
            // SQLite no la deja crecer más y responde lo mismo que con el disco lleno.
            await contexto.Database.ExecuteSqlRawAsync("PRAGMA max_page_count = 1", Cancelacion);
            contexto.Categorias.AddRange(Enumerable.Range(1, 500).Select(n => new Categoria($"Categoría {n}", n)));

            var error = await Should.ThrowAsync<DbUpdateException>(() => contexto.SaveChangesAsync(Cancelacion));

            error.InnerException.ShouldBeOfType<SqliteException>().SqliteErrorCode.ShouldBe(DiscoLleno);
            FalloDelDisco.Es(error).ShouldBeTrue();
            FalloDelDisco.EsAlGuardar(error).ShouldBeTrue();
        }

        await using var despues = baseDeDatos.NuevoContexto();
        (await despues.Categorias.CountAsync(Cancelacion)).ShouldBe(0);
    }

    // Una confirmación que falla llega igual que una lectura: no se sabe si lo último quedó guardado.
    [Fact]
    public void SinSaberSiFueAlGuardar_NoSeAfirma()
    {
        var error = new SqliteException("disk I/O error", 10);

        FalloDelDisco.Es(error).ShouldBeTrue();
        FalloDelDisco.EsAlGuardar(error).ShouldBeFalse();
    }

    [Fact]
    public void LoQueNoEsDelDisco_NoSeConfunde()
    {
        Exception[] otros =
        [
            new InvalidOperationException(),
            new SqliteException("malformed", BaseDanada),
            new DbUpdateException("UNIQUE", new SqliteException("UNIQUE", 19)),
        ];

        otros.ShouldAllBe(e => !FalloDelDisco.Es(e) && !FalloDelDisco.EsAlGuardar(e));
    }
}
