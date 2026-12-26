using Treoven.Domain.Common;
using Treoven.Domain.Productos;

namespace Treoven.Domain.Tests.Common;

public sealed class EntidadTests
{
    private static readonly DateTime Ahora = new(2026, 12, 21, 10, 0, 0);

    private static DatosDeProducto DatosValidos() =>
        new(null, "Libreta larga con pasta", CategoriaId: null, Money.De(14_900m), Money.De(35_000m), null);

    [Fact]
    public void Una_entidad_nueva_tiene_un_Id_version_7()
    {
        var producto = Producto.Crear(DatosValidos(), Ahora).Valor!;

        producto.Id.ShouldNotBe(Guid.Empty);
        producto.Id.Version.ShouldBe(7);
    }

    [Fact]
    public void Dos_entidades_nuevas_tienen_Id_distintos()
    {
        Producto.Crear(DatosValidos(), Ahora).Valor!.Id.ShouldNotBe(Producto.Crear(DatosValidos(), Ahora).Valor!.Id);
    }

    // El orden por Id desempata el orden de creación (líneas de una venta, movimientos del kardex).
    [Fact]
    public void Los_Id_siguen_el_orden_de_creacion()
    {
        var ids = Enumerable.Range(0, 5_000).Select(_ => Producto.Crear(DatosValidos(), Ahora).Valor!.Id).ToList();

        ids.ShouldBe(ids.Order().ToList());
        ids.Distinct().Count().ShouldBe(ids.Count);
    }

    // EF crea una entidad por cada fila que lee: eso no debe adelantar la hora guardada en los Id nuevos.
    // En cada milisegundo caben 4.096 Id. Aunque el reloj no avanzara, el adelanto no pasaría de los que hagan falta.
    [Fact]
    public void Crear_muchas_entidades_no_adelanta_la_hora_del_Id()
    {
        const int Productos = 20_000;
        const int IdsPorProducto = 2;
        const int IdsPorMilisegundo = 4_096;
        long antes = MilisegundoDe(Producto.Crear(DatosValidos(), Ahora).Valor!.Id);

        for (int i = 0; i < Productos; i++)
        {
            Producto.Crear(DatosValidos(), Ahora);
        }

        long despues = MilisegundoDe(Producto.Crear(DatosValidos(), Ahora).Valor!.Id);
        long reloj = Math.Max(antes, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        despues.ShouldBeLessThanOrEqualTo(reloj + (Productos + 2) * IdsPorProducto / IdsPorMilisegundo + 1);
    }

    private static long MilisegundoDe(Guid id)
    {
        Span<byte> bytes = stackalloc byte[16];
        id.TryWriteBytes(bytes, bigEndian: true, out _);
        return (long)System.Buffers.Binary.BinaryPrimitives.ReadUInt64BigEndian(bytes) >> 16;
    }
}
