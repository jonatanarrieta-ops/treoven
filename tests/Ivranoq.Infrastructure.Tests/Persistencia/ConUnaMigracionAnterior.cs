using System.Reflection;
using Ivranoq.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Ivranoq.Infrastructure.Tests.Persistencia;

// Mientras el programa tenga una sola migración, no hay otra forma de tener una base vieja que deba actualizarse.
internal sealed class ConUnaMigracionAnterior : IMigrationsAssembly
{
    public const string Anterior = "20000101000000_Anterior";

    public static DbContextOptionsBuilder<IvranoqDbContext> En(DbContextOptionsBuilder<IvranoqDbContext> opciones) =>
        opciones.ReplaceService<IMigrationsAssembly, ConUnaMigracionAnterior>();

    public static async Task DejarSoloLaAnteriorAsync(IvranoqDbContext contexto, CancellationToken cancellationToken)
    {
        var historial = contexto.GetService<IHistoryRepository>();
        await contexto.Database.ExecuteSqlRawAsync(historial.GetCreateScript(), cancellationToken);
        await contexto.Database.ExecuteSqlRawAsync(historial.GetInsertScript(new HistoryRow(Anterior, "10.0.0")), cancellationToken);
    }

    public Assembly Assembly => typeof(IvranoqDbContext).Assembly;

    public IReadOnlyDictionary<string, TypeInfo> Migrations { get; } =
        new SortedDictionary<string, TypeInfo>(
            typeof(IvranoqDbContext).Assembly.GetTypes()
                .Where(t => t.IsSubclassOf(typeof(Migration)))
                .ToDictionary(t => t.GetCustomAttribute<MigrationAttribute>()!.Id, t => t.GetTypeInfo()))
        {
            [Anterior] = typeof(SinCambios).GetTypeInfo(),
        };

    public ModelSnapshot? ModelSnapshot { get; } = (ModelSnapshot)Activator.CreateInstance(
        typeof(IvranoqDbContext).Assembly.GetTypes().Single(t => t.IsSubclassOf(typeof(ModelSnapshot))), nonPublic: true)!;

    public string? FindMigrationId(string nameOrId) => Migrations.Keys.FirstOrDefault(id => id == nameOrId);

    public Migration CreateMigration(TypeInfo migrationClass, string activeProvider)
    {
        var migracion = (Migration)Activator.CreateInstance(migrationClass)!;
        migracion.ActiveProvider = activeProvider;
        return migracion;
    }

    [DbContext(typeof(IvranoqDbContext))]
    private sealed class SinCambios : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }
    }
}
