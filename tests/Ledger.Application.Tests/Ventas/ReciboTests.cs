using Ledger.Application.Ventas;
using Ledger.Domain.Ventas;

namespace Ledger.Application.Tests.Ventas;

// La venta 9 de la maqueta: 230.000 a crédito, con 50.000 al vender.
public sealed class ReciboTests
{
    private static readonly DateTime Vendida = new(2026, 12, 21, 15, 0, 0);
    private static readonly DateTime Dia22 = new(2026, 12, 22, 9, 0, 0);
    private static readonly DateTime Dia23 = new(2026, 12, 23, 9, 0, 0);
    private static readonly DateTime Dia24 = new(2026, 12, 24, 11, 15, 0);
    private static readonly DateOnly Acordada = new(2027, 1, 15);

    private static readonly PagoRegistrado Inicial = Pago(Vendida, 50_000m, "Efectivo");

    [Fact]
    public void DeLaVenta_ConUnAbonoPosterior_QuedaComoAlVender()
    {
        var recibo = Recibo.DeLaVenta(Venta(Inicial, Pago(Dia24, 80_000m)));

        recibo.ShouldSatisfyAllConditions(
            r => r.Titulo.ShouldBe("Recibo de venta"),
            r => r.Numero.ShouldBe("9"),
            r => (r.Fecha, r.ConHora).ShouldBe((Vendida, true)),
            r => r.Cliente.ShouldBe("Carolina Ríos"),
            r => r.Lineas.ShouldBe([new LineaDeRecibo("Zapato formal negro", 2, 115_000m, 230_000m)]),
            r => r.Abono.ShouldBeNull(),
            r => (r.Total, r.Pagado, r.Saldo).ShouldBe((230_000m, 50_000m, 180_000m)),
            r => r.Metodo.ShouldBe("Efectivo"),
            r => r.FechaAcordada.ShouldBe(Acordada),
            r => r.PagoAnulado.ShouldBeNull(),
            r => r.Anulacion.ShouldBeNull());
    }

    [Fact]
    public void DelAbono_DiceLoQueHabiaPagadoYLoQueQuedaDebiendo()
    {
        var abono = Pago(Dia24, 80_000m);

        var recibo = Recibo.DelAbono(Venta(Inicial, abono), abono.Id);

        recibo.ShouldSatisfyAllConditions(
            r => r.Titulo.ShouldBe("Recibo de abono"),
            r => r.Numero.ShouldBe("9-1"),
            r => (r.Fecha, r.ConHora).ShouldBe((Dia24, true)),
            r => r.Cliente.ShouldBe("Carolina Ríos"),
            r => r.Lineas.ShouldBeEmpty(),
            r => r.Abono.ShouldBe(new AbonoDelRecibo(Vendida, 9, 50_000m)),
            r => (r.Total, r.Pagado, r.Saldo).ShouldBe((230_000m, 80_000m, 100_000m)),
            r => r.Metodo.ShouldBe("Nequi"),
            r => r.FechaAcordada.ShouldBe(Acordada),
            r => r.PagoAnulado.ShouldBeNull(),
            r => r.Anulacion.ShouldBeNull());
    }

    [Fact]
    public void DosAbonosElMismoDia_CadaUnoConSuSaldo()
    {
        var primero = Pago(Dia24, 80_000m);
        var segundo = Pago(Dia24.AddHours(3), 30_000m);
        var venta = Venta(Inicial, segundo, primero);

        Cuentas(venta, primero).ShouldBe(("9-1", 50_000m, 100_000m));
        Cuentas(venta, segundo).ShouldBe(("9-2", 130_000m, 70_000m));
    }

    [Fact]
    public void DosAbonosEnElMismoInstante_SeOrdenanPorId()
    {
        var primero = Pago(Dia24, 80_000m) with { Id = new Guid("019b4000-0000-7000-8000-000000000001") };
        var segundo = Pago(Dia24, 30_000m) with { Id = new Guid("019b4000-0000-7000-8000-000000000002") };
        var venta = Venta(Inicial, segundo, primero);

        Cuentas(venta, primero).ShouldBe(("9-1", 50_000m, 100_000m));
        Cuentas(venta, segundo).ShouldBe(("9-2", 130_000m, 70_000m));
    }

    // Al computador le atrasaron la hora entre la venta y los abonos.
    [Fact]
    public void ConLaHoraAtrasada_ElPagoHechoAlVenderSigueSiendoElPrimero()
    {
        var primero = Pago(Vendida.AddHours(-2), 80_000m);
        var segundo = Pago(Vendida.AddHours(-1), 30_000m);
        var venta = Venta(primero, segundo, Inicial);

        Cuentas(venta, primero).ShouldBe(("9-1", 50_000m, 100_000m));
        Cuentas(venta, segundo).ShouldBe(("9-2", 130_000m, 70_000m));
    }

    // Se anotó de segundo, aunque su fecha sea la de la venta.
    [Fact]
    public void AbonoConFechaAnterior_SeNumeraPorCuandoSeRegistro()
    {
        var primero = Pago(Dia22, 80_000m);
        var segundo = Pago(Dia24, 30_000m) with { Fecha = Vendida.Date };
        var venta = Venta(segundo, Inicial, primero);

        Cuentas(venta, primero).ShouldBe(("9-1", 50_000m, 100_000m));
        Cuentas(venta, segundo).ShouldBe(("9-2", 130_000m, 70_000m));
    }

    [Fact]
    public void AbonoDeOtroDia_VaSinHora()
    {
        var abono = Pago(Dia24, 80_000m) with { Fecha = Dia23.Date };

        var recibo = Recibo.DelAbono(Venta(Inicial, abono), abono.Id);

        (recibo.Fecha, recibo.ConHora).ShouldBe((Dia23.Date, false));
    }

    [Fact]
    public void AbonoAnulado_ConservaSuNumeroYElSiguienteEsOtro()
    {
        var anulado = Anular(Pago(Dia22, 80_000m), Dia23, "Se anotó dos veces");
        var siguiente = Pago(Dia24, 30_000m);
        var venta = Venta(Inicial, anulado, siguiente);

        Cuentas(venta, anulado).ShouldBe(("9-1", 50_000m, 100_000m));
        Recibo.DelAbono(venta, anulado.Id).Anulacion.ShouldBe(new AnulacionDeRecibo(Dia23, "Se anotó dos veces"));
        Cuentas(venta, siguiente).ShouldBe(("9-2", 50_000m, 150_000m));
        Recibo.DelAbono(venta, siguiente.Id).Anulacion.ShouldBeNull();
        Recibo.DeLaVenta(venta).Anulacion.ShouldBeNull();
    }

    [Fact]
    public void YaPagado_NoCuentaLoAnuladoAntes_PeroSiLoAnuladoDespues()
    {
        var anuladoAntes = Anular(Pago(Dia22, 20_000m), Dia23, "Error");
        var anuladoDespues = Anular(Pago(Dia22.AddHours(1), 10_000m), Dia24.AddMinutes(1), "Error");
        var abono = Pago(Dia24, 80_000m);

        Cuentas(Venta(Inicial, anuladoAntes, anuladoDespues, abono), abono).ShouldBe(("9-3", 60_000m, 90_000m));
    }

    [Fact]
    public void YaPagado_NoCuentaLoAnuladoEnEseMismoInstante()
    {
        var anulado = Anular(Pago(Dia22, 20_000m), Dia24, "Error");
        var abono = Pago(Dia24, 80_000m);

        Cuentas(Venta(Inicial, anulado, abono), abono).ShouldBe(("9-2", 50_000m, 100_000m));
    }

    [Fact]
    public void AbonoQueSalda_DejaSaldoCero()
    {
        var abono = Pago(Dia24, 180_000m);

        Cuentas(Venta(Inicial, abono), abono).ShouldBe(("9-1", 50_000m, 0m));
    }

    [Fact]
    public void VentaAnulada_AnulaElReciboDeSusAbonos()
    {
        var abonoAnulado = Anular(Pago(Dia22, 20_000m), Dia23, "Se anotó mal");
        var abono = Pago(Dia23, 80_000m);
        var venta = Venta(Inicial, abonoAnulado, abono) with
        {
            Anulada = true,
            FechaAnulacion = Dia24,
            MotivoAnulacion = "Devolvió el producto",
        };
        var deLaVenta = new AnulacionDeRecibo(Dia24, "Devolvió el producto");

        Recibo.DeLaVenta(venta).Anulacion.ShouldBe(deLaVenta);
        Recibo.DelAbono(venta, abono.Id).Anulacion.ShouldBe(deLaVenta);
        Recibo.DelAbono(venta, abonoAnulado.Id).Anulacion.ShouldBe(new AnulacionDeRecibo(Dia23, "Se anotó mal"));
    }

    [Fact]
    public void AbonoInicialAnulado_SigueEnElReciboYDiceCuando()
    {
        var recibo = Recibo.DeLaVenta(Venta(Anular(Inicial, Dia23, "Error")));

        (recibo.Pagado, recibo.Metodo, recibo.Saldo).ShouldBe((50_000m, "Efectivo", 180_000m));
        recibo.PagoAnulado.ShouldBe(Dia23);
        recibo.Anulacion.ShouldBeNull();
    }

    [Fact]
    public void AbonoInicialAnulado_NoCuentaEnElSiguienteNiSeDiceAhi()
    {
        var abono = Pago(Dia24, 80_000m);

        var recibo = Recibo.DelAbono(Venta(Anular(Inicial, Dia23, "Error"), abono), abono.Id);

        (recibo.Abono!.YaPagado, recibo.Saldo).ShouldBe((0m, 150_000m));
        recibo.PagoAnulado.ShouldBeNull();
    }

    [Fact]
    public void VentaAnulada_ConSuAbonoInicialYaAnulado_DiceLasDosCosas()
    {
        var recibo = Recibo.DeLaVenta(Venta(Anular(Inicial, Dia23, "Error")) with
        {
            Anulada = true,
            FechaAnulacion = Dia24,
            MotivoAnulacion = "Devolvió el producto",
        });

        recibo.PagoAnulado.ShouldBe(Dia23);
        recibo.Anulacion.ShouldBe(new AnulacionDeRecibo(Dia24, "Devolvió el producto"));
    }

    [Fact]
    public void Contado_QuedaPagadaYSinFechaAcordada()
    {
        var venta = Venta(Pago(Vendida, 230_000m, "Efectivo")) with
        {
            Condicion = CondicionDePago.Contado,
            FechaAcordada = null,
        };

        var recibo = Recibo.DeLaVenta(venta);

        (recibo.Total, recibo.Pagado, recibo.Saldo).ShouldBe((230_000m, 230_000m, 0m));
        recibo.Metodo.ShouldBe("Efectivo");
        recibo.FechaAcordada.ShouldBeNull();
    }

    [Fact]
    public void CreditoSinAbono_DebeTodo()
    {
        var recibo = Recibo.DeLaVenta(Venta(Pago(Dia24, 80_000m)));

        (recibo.Pagado, recibo.Metodo, recibo.Saldo).ShouldBe((0m, null, 230_000m));
    }

    [Fact]
    public void DelAbono_ConElPagoDeLaVenta_Lanza() =>
        Should.Throw<ArgumentException>(() => Recibo.DelAbono(Venta(Inicial), Inicial.Id));

    [Fact]
    public void DelAbono_ConUnPagoDeOtraVenta_Lanza() =>
        Should.Throw<ArgumentException>(() => Recibo.DelAbono(Venta(Inicial), Guid.CreateVersion7()));

    [Fact]
    public void NumeroDelAbono_DelPagoInicial_EsNulo() =>
        Recibo.NumeroDelAbono(Venta(Inicial), Inicial.Id).ShouldBeNull();

    private static (string Numero, decimal YaPagado, decimal Saldo) Cuentas(VentaDetalle venta, PagoRegistrado abono)
    {
        var recibo = Recibo.DelAbono(venta, abono.Id);
        return (recibo.Numero, recibo.Abono!.YaPagado, recibo.Saldo);
    }

    private static PagoRegistrado Pago(DateTime registrado, decimal monto, string metodo = "Nequi") =>
        new(Guid.CreateVersion7(), registrado, registrado, monto, metodo, Guid.CreateVersion7(), false, null, null);

    private static PagoRegistrado Anular(PagoRegistrado pago, DateTime cuando, string motivo) =>
        pago with { Anulado = true, FechaAnulacion = cuando, MotivoAnulacion = motivo };

    private static VentaDetalle Venta(params PagoRegistrado[] pagos) => new(
        Guid.CreateVersion7(), 9, Vendida, "Carolina Ríos", null, "Tienda", Guid.CreateVersion7(), CondicionDePago.Credito,
        230_000m, 10m, 23_000m, 230_000m - pagos.Where(p => !p.Anulado).Sum(p => p.Monto), false, null, null,
        [new LineaVendida(Guid.CreateVersion7(), "Zapato formal negro", 2, 115_000m, null)], pagos, Acordada);
}
