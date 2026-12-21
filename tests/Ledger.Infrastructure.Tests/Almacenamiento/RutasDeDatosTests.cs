using Ledger.Infrastructure.Almacenamiento;

namespace Ledger.Infrastructure.Tests.Almacenamiento;

public sealed class RutasDeDatosTests
{
    [Fact]
    public void Carpeta_por_defecto_es_Ledger_en_LocalAppData()
    {
        RutasDeDatos.CarpetaPorDefecto().ShouldBe(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ledger"));
    }

    [Fact]
    public void La_variable_de_entorno_se_llama_LEDGER_CARPETA_DATOS()
    {
        RutasDeDatos.VariableCarpetaDatos.ShouldBe("LEDGER_CARPETA_DATOS");
    }
}
