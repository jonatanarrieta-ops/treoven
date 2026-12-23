using Ledger.Desktop.Caja;

namespace Ledger.Desktop.Tests.Caja;

// Lo que se cuenta al cerrar: billete por billete o solo el total.
public sealed class ContarElCajonTests : PruebasDeCierre
{
    [Fact]
    public void Contar_SumaBilletesYMonedas()
    {
        Contar(1, 3, 6, 3, 3, 4, 3, 3, 2, 1, 0);

        _cierre.Contado.ShouldBe("$ 428.000");
        _cierre.Resultado.ShouldNotBeNull().Lectura.ShouldBe("Faltan $ 2.000");
        _cierre.Resultado.Tono.ShouldBe(TonoDelDia.Falta);
        _cierre.PideNota.ShouldBeTrue();
        _cierre.Billetes[1].TextoDelSubtotal.ShouldBe("$ 150.000");
        _cierre.Monedas[4].TextoDelSubtotal.ShouldBe("–");
    }

    [Fact]
    public async Task PasarASoloElTotal_LlevaLoContado()
    {
        Contar(1, 3, 6, 3, 3, 4, 3, 3, 2, 1, 0);

        _cierre.SoloElTotal = true;
        (_cierre.Total, _cierre.Contado).ShouldBe(("428.000", "$ 428.000"));

        _cierre.Total = "430.000";
        (_cierre.Contado, _cierre.Resultado!.Lectura).ShouldBe(("$ 430.000", "Cuadra"));
        await _cierre.CerrarCommand.ExecuteAsync(null);
        _servicio.Cierres.ShouldBe([(IdDeHoy, 430_000m, 430_000m, null)]);
    }

    [Fact]
    public void VolverAContar_ConservaLosBilletes()
    {
        Contar(1, 3);
        _cierre.SoloElTotal = true;
        _cierre.Total = "999";

        _cierre.SoloElTotal = false;

        _cierre.Billetes.Select(b => b.Cantidad).ShouldBe(["1", "3", "", "", "", ""]);
        _cierre.Contado.ShouldBe("$ 250.000");
    }

    // Sin billetes contados no hay nada que llevar: el total escrito se queda.
    [Fact]
    public void IrYVolverSinContarBilletes_ConservaElTotal()
    {
        _cierre.SoloElTotal = true;
        _cierre.Total = "428.000";

        _cierre.SoloElTotal = false;
        _cierre.Contado.ShouldBe("–");
        _cierre.SoloElTotal = true;

        _cierre.Total.ShouldBe("428.000");
    }

    [Theory]
    [InlineData("tres")]
    [InlineData("-2")]
    [InlineData("1,5")]
    [InlineData("1.000")]
    [InlineData("100000")]
    [InlineData("012345")]
    public async Task CantidadNoEntendida_LoDiceYNoCierra(string cantidad)
    {
        var enfocados = Enfocados();
        Contar(4, 0, 1, 1);
        _cierre.Monedas[1].Cantidad = cantidad;

        (_cierre.Contado, _cierre.Resultado).ShouldBe(("–", null));
        (_cierre.Monedas[1].SeEntiende, _cierre.Monedas[1].TextoDelSubtotal).ShouldBe((false, "Revise"));
        await _cierre.CerrarCommand.ExecuteAsync(null);

        _servicio.Cierres.ShouldBeEmpty();
        _cierre.Aviso.Mensaje.ShouldBe("Monedas de $\u00a0500: escriba la cantidad con un número entero y sin puntos, hasta 99999.");
        enfocados.ShouldBe([CampoDeCierre.Casillas]);
        _cierre.SoloElTotal = true;
        _cierre.Total.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("12.50")]
    [InlineData("cuatrocientos")]
    public async Task TotalNoEntendido_LoDiceYNoCierra(string total)
    {
        _cierre.SoloElTotal = true;
        _cierre.Total = total;

        await _cierre.CerrarCommand.ExecuteAsync(null);

        _servicio.Cierres.ShouldBeEmpty();
        (_cierre.Contado, _cierre.Resultado, _cierre.Aviso.EstaVisible).ShouldBe(("–", null, true));
    }

    [Fact]
    public void CantidadEnorme_NoRevienta()
    {
        foreach (var casilla in _cierre.Billetes.Concat(_cierre.Monedas))
        {
            casilla.Cantidad = "999999999999999999";
        }

        _cierre.Contado.ShouldBe("–");
        foreach (var casilla in _cierre.Billetes.Concat(_cierre.Monedas))
        {
            casilla.Cantidad = "99999";
            casilla.MasCommand.Execute(null);
            casilla.Cantidad.ShouldBe("99999");
        }

        _cierre.Contado.ShouldBe("$ 18.884.811.150");
    }

    [Fact]
    public void Menos_EnCero_SeQuedaEnCero()
    {
        var billete = _cierre.Billetes[0];
        billete.MenosCommand.Execute(null);
        billete.Cantidad.ShouldBeEmpty();

        billete.MasCommand.Execute(null);
        billete.MasCommand.Execute(null);
        billete.Cantidad.ShouldBe("2");
        for (int i = 0; i < 3; i++)
        {
            billete.MenosCommand.Execute(null);
        }

        (billete.Cantidad, billete.Subtotal).ShouldBe(("0", 0m));
        _cierre.Contado.ShouldBe("$ 0");
    }

    [Fact]
    public void MasYMenos_NoBorranLoQueNoSeEntiende()
    {
        _cierre.Billetes[0].Cantidad = "1o";
        _cierre.Billetes[0].MasCommand.Execute(null);
        _cierre.Billetes[0].MenosCommand.Execute(null);

        _cierre.Billetes[0].Cantidad.ShouldBe("1o");
    }
}
