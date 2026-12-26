using System.Diagnostics;
using System.IO;
using Ivranoq.Desktop.Tests.Common;

namespace Ivranoq.Desktop.Tests.Arranque;

public class CondicionesDeUsoTests
{
    private const string Condiciones = "CONDICIONES-DE-USO.txt";

    [Fact]
    public void CadaArchivoDeLicencias_VaConElPrograma()
    {
        var delRepositorio = Directory.GetFiles(Path.Combine(Repositorio.Raiz(), "licencias")).Select(Path.GetFileName).ToList();
        var entregados = Directory.GetFiles(EnLaSalida("licencias")).Select(Path.GetFileName);

        delRepositorio.ShouldContain(Condiciones);
        delRepositorio.Except(entregados).ShouldBeEmpty();
    }

    [Fact]
    public void Condiciones_NombranAlMismoTitularQueElPrograma()
    {
        string? derechos = FileVersionInfo.GetVersionInfo(EnLaSalida("Ivranoq.exe")).LegalCopyright;

        derechos.ShouldNotBeNullOrWhiteSpace();
        File.ReadAllText(EnLaSalida("licencias", Condiciones)).ShouldContain($"Derechos de autor {derechos}.");
    }

    private static string EnLaSalida(params string[] partes) => Path.Combine([AppContext.BaseDirectory, .. partes]);
}
