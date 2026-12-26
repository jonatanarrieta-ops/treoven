using System.Diagnostics;
using System.IO;
using System.Reflection;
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
    public void Condiciones_TerminanConElTextoDeLaLicencia() =>
        LeerCondiciones().ShouldEndWith("\n\n" + LeerLicencia());

    [Fact]
    public void LicenciaYCondiciones_CoincidenConElPrograma()
    {
        var programa = FileVersionInfo.GetVersionInfo(EnLaSalida("Ivranoq.exe"));
        string? contacto = typeof(App).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(d => d.Key == "Contacto").Value;
        string condiciones = LeerCondiciones();

        programa.CompanyName.ShouldNotBeNullOrWhiteSpace();
        contacto.ShouldNotBeNullOrWhiteSpace();
        condiciones.ShouldContain($"\nVersión {programa.FileMajorPart}.{programa.FileMinorPart}.{programa.FileBuildPart}, ");
        condiciones.ShouldContain($"\nAutor: {programa.CompanyName}.\n");
        condiciones.ShouldContain($"\nContacto: {contacto}\n");
        LeerLicencia().ShouldContain($"\n{programa.LegalCopyright.ShouldNotBeNull().Replace("©", "Copyright (c)")}\n");
    }

    private static string LeerCondiciones() => Leer(EnLaSalida("licencias", Condiciones));

    private static string LeerLicencia() => Leer(Path.Combine(Repositorio.Raiz(), "LICENSE"));

    private static string Leer(string ruta) => File.ReadAllText(ruta).ReplaceLineEndings("\n").TrimEnd();

    private static string EnLaSalida(params string[] partes) => Path.Combine([AppContext.BaseDirectory, .. partes]);
}
