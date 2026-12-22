using Ledger.Domain.Common;
using Ledger.Domain.Compras;
using Ledger.Domain.Gastos;

namespace Ledger.Domain.Tests.Gastos;

public sealed class GastoTests
{
    private static DatosDeGasto Datos(
        string? concepto = "Arriendo", decimal valor = 800_000m, TipoGasto tipo = TipoGasto.Fijo, string? nota = null) =>
        new(tipo, concepto, new DateOnly(2026, 11, 30), Money.De(valor), null, nota);

    [Fact]
    public void Crear_LimpiaEspaciosYGuardaLosDatos()
    {
        var proveedor = Proveedor.Crear("Bolsas El Puerto", null).Valor;

        var gasto = Gasto.Crear(Datos(" Bolsas ", 25_000m, TipoGasto.Variable, "  ") with { Proveedor = proveedor }).Valor;

        gasto.Concepto.ShouldBe("Bolsas");
        gasto.Tipo.ShouldBe(TipoGasto.Variable);
        gasto.Valor.ShouldBe(Money.De(25_000m));
        gasto.Proveedor.ShouldBeSameAs(proveedor);
        gasto.Nota.ShouldBeNull();
    }

    [Theory]
    [InlineData(" ", 1, "Escriba el concepto")]
    [InlineData("Luz", 0, "mayor que cero")]
    [InlineData("Luz", -5_000, "mayor que cero")]
    public void Crear_Validaciones(string concepto, double valor, string mensaje) =>
        Gasto.Crear(Datos(concepto, (decimal)valor)).Error!.ShouldContain(mensaje);

    [Fact]
    public void Crear_TipoInexistente_Falla() =>
        Gasto.Crear(Datos() with { Tipo = (TipoGasto)9 }).Error.ShouldBe("Elija si el gasto es fijo o variable.");

    // Uno más grande no cabría en la base o desbordaría los totales.
    [Fact]
    public void Crear_ValorQueNoSePuedeRegistrar_Falla()
    {
        Gasto.Crear(Datos(valor: Money.MaximoRegistrable.Valor)).EsExitoso.ShouldBeTrue();
        Gasto.Crear(Datos(valor: Money.MaximoRegistrable.Valor + 1m)).Error.ShouldBe("El valor del gasto es demasiado grande. Revíselo.");
    }

    [Theory]
    [InlineData(2027, 2, 28)]
    [InlineData(2028, 2, 29)]
    [InlineData(2026, 4, 30)]
    [InlineData(2026, 12, 31)]
    public void FechaEnMes_ConservaElDiaOUsaElUltimoDelMes(int anio, int mes, int dia)
    {
        var arriendo = Gasto.Crear(Datos() with { Fecha = new DateOnly(2026, 1, 31) }).Valor;

        arriendo.FechaEnMes(anio, mes).ShouldBe(new DateOnly(anio, mes, dia));
    }
}
