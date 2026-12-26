using Treoven.Infrastructure.Almacenamiento;

namespace Treoven.Infrastructure.Tests.Almacenamiento;

public sealed class RutasDeDatosTests
{
    [Fact]
    public void Carpeta_por_defecto_es_Ivranoq_en_LocalAppData()
    {
        RutasDeDatos.CarpetaPorDefecto().ShouldBe(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ivranoq"));
    }

    [Fact]
    public void Con_la_variable_puesta_los_datos_van_a_esa_carpeta() => ConLaVariable(@"D:\tienda de prueba", () =>
        RutasDeDatos.PorDefecto().ArchivoBaseDeDatos.ShouldBe(@"D:\tienda de prueba\ivranoq.db"));

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Sin_la_variable_van_a_la_carpeta_por_defecto(string? valor) => ConLaVariable(valor, () =>
        RutasDeDatos.PorDefecto().CarpetaRaiz.ShouldBe(RutasDeDatos.CarpetaPorDefecto()));

    [Fact]
    public void Bytes_libres_son_los_del_disco_de_los_datos_aunque_la_carpeta_no_exista_todavia() =>
        new RutasDeDatos(Path.Combine(Path.GetTempPath(), "no-existe")).BytesLibres().ShouldNotBeNull().ShouldBeGreaterThan(0);

    [Fact]
    public void Bytes_libres_en_una_carpeta_de_red_no_se_saben() =>
        new RutasDeDatos(@"\\servidor\tienda").BytesLibres().ShouldBeNull();

    [Fact]
    public void La_variable_de_entorno_se_llama_IVRANOQ_CARPETA_DATOS()
    {
        RutasDeDatos.VariableCarpetaDatos.ShouldBe("IVRANOQ_CARPETA_DATOS");
    }

    // Ninguna otra prueba de este proyecto la lee, y las de esta clase no corren a la vez.
    private static void ConLaVariable(string? valor, Action prueba)
    {
        string? antes = Environment.GetEnvironmentVariable(RutasDeDatos.VariableCarpetaDatos);
        Environment.SetEnvironmentVariable(RutasDeDatos.VariableCarpetaDatos, valor);
        try
        {
            prueba();
        }
        finally
        {
            Environment.SetEnvironmentVariable(RutasDeDatos.VariableCarpetaDatos, antes);
        }
    }
}
