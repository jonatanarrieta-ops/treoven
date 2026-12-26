using System.IO;
using System.Reflection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Treoven.Desktop.Arranque;

namespace Treoven.Desktop.Tests.Arranque;

public sealed class AvisosDeArranqueTests : IDisposable
{
    private readonly string _carpeta = Directory.CreateTempSubdirectory("treoven-avisos-").FullName;

    [Fact]
    public void BaseQueNoAbre_ConRespaldos_DiceDondeEstanYQuePidaAyuda()
    {
        File.WriteAllText(Path.Combine(_carpeta, "respaldo-automatico-2026-12-01.zip"), "respaldo");

        string aviso = AvisosDeArranque.BaseQueNoAbre(_carpeta);

        aviso.ShouldContain($"Hay respaldos de sus datos en:\n{_carpeta}");
        aviso.ShouldContain("pida ayuda técnica");
    }

    [Fact]
    public void BaseQueNoAbre_SinRespaldos_NoLosPromete()
    {
        AvisosDeArranque.BaseQueNoAbre(_carpeta).ShouldNotContain("respaldos");
        AvisosDeArranque.BaseQueNoAbre(Path.Combine(_carpeta, "no-existe")).ShouldNotContain("respaldos");
    }

    // También sale cuando ya se aplicó una migración o se terminó una restauración.
    [Fact]
    public void NoAbrio_NoPrometeQueLosDatosSiguenIguales() => AvisosDeArranque.NoAbrio.ShouldNotContain("no se modificaron");

    [Fact]
    public void SiElDiscoNoDejaGuardar_LoDiceSinPedirQueCierren()
    {
        var lleno = new SqliteException("database or disk is full", 13);

        string alGuardar = App.AvisoPara(new DbUpdateException("No se guardó", lleno));
        string sinSaber = App.AvisoPara(lleno);

        alGuardar.ShouldContain("no quedó guardado");
        sinSaber.ShouldContain("revise si quedó");
        sinSaber.ShouldNotContain("no quedó guardado");
        new[] { alGuardar, sinSaber }.ShouldAllBe(t => t.Contains("espacio") && t.Contains("No cierre Treoven"));
    }

    [Fact]
    public void OtroError_SoloPideCerrarSinUnaVentaEnPantalla() =>
        App.AvisoPara(new InvalidOperationException()).ShouldBe(
            "Ocurrió un error inesperado.\n\n" +
            "Si el problema continúa, cierre y vuelva a abrir Treoven cuando no tenga una venta en pantalla.");

    [Fact]
    public void Ninguno_PrometeUnRegistroQueTalVezNoExiste()
    {
        var textos = typeof(AvisosDeArranque).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(c => (string)c.GetRawConstantValue()!)
            .Append(AvisosDeArranque.BaseQueNoAbre(_carpeta))
            .ToList();

        textos.Count.ShouldBeGreaterThan(4);
        textos.ShouldAllBe(t => !t.Contains("registro"));
    }

    public void Dispose() => Directory.Delete(_carpeta, recursive: true);
}
