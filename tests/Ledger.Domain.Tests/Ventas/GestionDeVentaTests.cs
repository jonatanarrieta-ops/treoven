using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Ledger.Domain.Ventas;

namespace Ledger.Domain.Tests.Ventas;

public sealed class GestionDeVentaTests
{
    private static readonly FormaDePago Efectivo = new(Guid.CreateVersion7(), EnEfectivo: true);
    private static readonly FormaDePago Transferencia = new(Guid.CreateVersion7(), EnEfectivo: false);
    private static readonly Guid TiendaFisica = Guid.CreateVersion7();
    private static readonly Guid RedesSociales = Guid.CreateVersion7();
    private static readonly DateTime FechaVenta = new(2026, 12, 1, 10, 0, 0);
    private static readonly DateTime Ahora = new(2026, 12, 3, 16, 30, 0);
    private static readonly DateOnly Hoy = DateOnly.FromDateTime(Ahora);

    private readonly Producto _libreta;
    private readonly Cliente _laura = Cliente.Crear("Laura", null, FechaVenta).Valor;

    public GestionDeVentaTests()
    {
        _libreta = Producto.Crear(
            new DatosDeProducto(null, "Libreta", null, Money.De(15_000m), Money.De(48_000m), null), FechaVenta).Valor;
        _libreta.RegistrarStockInicial(5, FechaVenta);
    }

    private Venta Vender(CondicionDePago condicion, decimal abono = 0m, int cantidad = 2, DateOnly? fechaAcordada = null)
    {
        var datos = new DatosDeVenta(
            _laura, TiendaFisica, condicion, Percentage.De(10m), Efectivo, Money.De(abono),
            [new LineaDeVenta(_libreta, cantidad, Money.De(48_000m))], fechaAcordada);
        return Venta.Registrar(datos, FechaVenta).Valor.Venta;
    }

    [Fact]
    public void Abono_BajaElSaldoYAlLlegarACeroQuedaPagada()
    {
        var venta = Vender(CondicionDePago.Credito, abono: 16_000m);

        venta.RegistrarAbono(Money.De(30_000m), Transferencia, Hoy, Ahora).EsExitoso.ShouldBeTrue();
        venta.Saldo.ShouldBe(Money.De(50_000m));

        var saldo = venta.Saldar(Efectivo, Hoy, Ahora).Valor;

        saldo.Monto.ShouldBe(Money.De(50_000m));
        saldo.Fecha.ShouldBe(Ahora);
        venta.Saldo.ShouldBe(Money.Cero);
        venta.Pagos.Count.ShouldBe(3);
    }

    [Fact]
    public void Abono_DeOtroDia_GuardaEseDia()
    {
        var venta = Vender(CondicionDePago.Credito);

        var pago = venta.RegistrarAbono(Money.De(10_000m), Efectivo, new DateOnly(2026, 12, 2), Ahora).Valor;

        pago.Fecha.ShouldBe(new DateTime(2026, 12, 2));
    }

    [Fact]
    public void RegistrarAbono_ConFechaDeAyer_QuedaRegistradoHoy()
    {
        var ahora = new DateTime(2026, 12, 22, 16, 30, 0);
        var venta = Vender(CondicionDePago.Credito);

        var pago = venta.RegistrarAbono(Money.De(10_000m), Efectivo, new DateOnly(2026, 12, 21), ahora).Valor;

        pago.Fecha.ShouldBe(new DateTime(2026, 12, 21));
        pago.Registrado.ShouldBe(ahora);
    }

    [Fact]
    public void AbonarYSaldar_GuardanSiFueEnEfectivo()
    {
        var venta = Vender(CondicionDePago.Credito);

        venta.RegistrarAbono(Money.De(10_000m), Transferencia, Hoy, Ahora).Valor.EnEfectivo.ShouldBeFalse();
        venta.Saldar(Efectivo, Hoy, Ahora).Valor.EnEfectivo.ShouldBeTrue();
    }

    [Fact]
    public void Abono_Validaciones()
    {
        var venta = Vender(CondicionDePago.Credito);

        venta.RegistrarAbono(Money.Cero, Efectivo, Hoy, Ahora).Error.ShouldBe("El abono debe ser mayor que cero.");
        venta.RegistrarAbono(Money.De(96_001m), Efectivo, Hoy, Ahora).Error
            .ShouldBe("El abono no puede ser mayor que lo que se debe.");
        venta.RegistrarAbono(Money.De(1m), Efectivo, new DateOnly(2026, 11, 30), Ahora).Error
            .ShouldBe("La fecha del abono no puede ser anterior a la venta.");
        venta.RegistrarAbono(Money.De(1m), Efectivo, Hoy.AddDays(1), Ahora).Error
            .ShouldBe("La fecha del abono no puede ser futura.");
        Vender(CondicionDePago.Contado).RegistrarAbono(Money.De(1m), Efectivo, Hoy, Ahora).Error
            .ShouldBe("Esta venta ya está pagada.");
        venta.Saldo.ShouldBe(Money.De(96_000m));
    }

    [Fact]
    public void AnularAbono_DevuelveElSaldoYConservaElPago()
    {
        var venta = Vender(CondicionDePago.Credito, abono: 96_000m);
        var abono = venta.Pagos.Single().Id;

        venta.AnularAbono(abono, "Se registró dos veces", Ahora).EsExitoso.ShouldBeTrue();

        venta.Saldo.ShouldBe(Money.De(96_000m));
        var pago = venta.Pagos.Single();
        pago.Anulado.ShouldBeTrue();
        pago.MotivoAnulacion.ShouldBe("Se registró dos veces");
        venta.AnularAbono(abono, "otra vez", Ahora).Error.ShouldBe("El abono no existe o ya está anulado.");
    }

    [Fact]
    public void AnularAbono_DeContadoOSinMotivo_Falla()
    {
        var contado = Vender(CondicionDePago.Contado);
        var credito = Vender(CondicionDePago.Credito, abono: 1_000m);

        contado.AnularAbono(contado.Pagos.Single().Id, "error", Ahora).Error!.ShouldContain("anule la venta");
        credito.AnularAbono(credito.Pagos.Single().Id, " ", Ahora).Error.ShouldBe("Escriba el motivo de la anulación.");
    }

    [Fact]
    public void Anular_DevuelveElStockConSuCostoYBloqueaCambios()
    {
        var venta = Vender(CondicionDePago.Credito, abono: 10_000m);

        var movimientos = venta.Anular(" Cliente devolvió todo ", new Dictionary<Guid, Producto> { [_libreta.PresentacionUnica.Id] = _libreta }, Ahora).Valor;

        venta.Anulada.ShouldBeTrue();
        venta.MotivoAnulacion.ShouldBe("Cliente devolvió todo");
        _libreta.StockActual.ShouldBe(5);
        _libreta.Costo.ShouldBe(Money.De(15_000m));
        var movimiento = movimientos.Single();
        movimiento.Tipo.ShouldBe(TipoMovimiento.DevolucionAnulacionVenta);
        movimiento.Cantidad.ShouldBe(2);
        movimiento.Venta.ShouldBeSameAs(venta);
        venta.RegistrarAbono(Money.De(1m), Efectivo, Hoy, Ahora).Error!.ShouldContain("anulada");
        venta.CorregirComision(null).Error.ShouldBe("La venta está anulada.");
        venta.Anular("otra", new Dictionary<Guid, Producto> { [_libreta.PresentacionUnica.Id] = _libreta }, Ahora).Error.ShouldBe("La venta ya está anulada.");
    }

    [Fact]
    public void Anular_SinMotivo_NoTocaElStock()
    {
        var venta = Vender(CondicionDePago.Contado);

        venta.Anular(null, new Dictionary<Guid, Producto> { [_libreta.PresentacionUnica.Id] = _libreta }, Ahora).Error
            .ShouldBe("Escriba el motivo de la anulación.");
        _libreta.StockActual.ShouldBe(3);
    }

    [Fact]
    public void CorregirComision_RecalculaSinCambiarLoQueSeDebe()
    {
        var venta = Vender(CondicionDePago.Credito);

        venta.CorregirComision(Percentage.De(5m));
        venta.Comision.ShouldBe(Money.De(4_800m));

        venta.CorregirComision(null);
        venta.PorcentajeComision.ShouldBe(Percentage.Cero);
        venta.Comision.ShouldBe(Money.Cero);
        venta.Saldo.ShouldBe(Money.De(96_000m));
    }

    [Fact]
    public void CambiarDatos_CambiaClienteCanalYMetodoDelPagoDeContado()
    {
        var venta = Vender(CondicionDePago.Contado);

        venta.CambiarDatos(null, RedesSociales, Transferencia, null, Hoy).EsExitoso.ShouldBeTrue();

        venta.Cliente.ShouldBeNull();
        venta.CanalVentaId.ShouldBe(RedesSociales);
        venta.Pagos.Single().MetodoPagoId.ShouldBe(Transferencia.MetodoPagoId);
        Vender(CondicionDePago.Credito).CambiarDatos(null, TiendaFisica, null, null, Hoy).Error!.ShouldContain("necesita el cliente");
    }

    [Fact]
    public void CambiarDatos_AOtroMetodo_CambiaEnEfectivo()
    {
        var venta = Vender(CondicionDePago.Contado);

        venta.CambiarDatos(_laura, TiendaFisica, Transferencia, null, Hoy).EsExitoso.ShouldBeTrue();
        venta.Pagos.Single().EnEfectivo.ShouldBeFalse();

        venta.CambiarDatos(_laura, TiendaFisica, Efectivo, null, Hoy).EsExitoso.ShouldBeTrue();
        venta.Pagos.Single().EnEfectivo.ShouldBeTrue();
        venta.Pagos.Single().Registrado.ShouldBe(FechaVenta);
    }

    // La marca del método pudo cambiar en Ajustes después de vender: el pago ya hecho no cambia.
    [Fact]
    public void CambiarDatos_AlMismoMetodo_ConservaEnEfectivo()
    {
        var nequi = Guid.CreateVersion7();
        var venta = Vender(CondicionDePago.Contado);
        venta.CambiarDatos(_laura, TiendaFisica, new FormaDePago(nequi, EnEfectivo: false), null, Hoy).EsExitoso.ShouldBeTrue();

        venta.CambiarDatos(_laura, RedesSociales, new FormaDePago(nequi, EnEfectivo: true), null, Hoy).EsExitoso.ShouldBeTrue();

        venta.Pagos.Single().EnEfectivo.ShouldBeFalse();
    }

    [Fact]
    public void CambiarDatos_ConLaMismaFechaYaVencida_NoFalla()
    {
        var acordada = DateOnly.FromDateTime(FechaVenta);
        var venta = Vender(CondicionDePago.Credito, fechaAcordada: acordada);

        venta.CambiarDatos(_laura, RedesSociales, null, acordada, Hoy).EsExitoso.ShouldBeTrue();

        venta.FechaAcordada.ShouldBe(acordada);
        venta.CanalVentaId.ShouldBe(RedesSociales);
    }

    [Fact]
    public void CambiarDatos_ConOtraFechaPasada_Falla()
    {
        var venta = Vender(CondicionDePago.Credito, fechaAcordada: Hoy);

        venta.CambiarDatos(_laura, RedesSociales, null, Hoy.AddDays(-1), Hoy).Error
            .ShouldBe("La fecha acordada no puede ser anterior a hoy.");

        venta.FechaAcordada.ShouldBe(Hoy);
        venta.CanalVentaId.ShouldBe(TiendaFisica);
    }

    [Fact]
    public void CambiarDatos_SinFecha_LaQuita()
    {
        var venta = Vender(CondicionDePago.Credito, fechaAcordada: Hoy);

        venta.CambiarDatos(_laura, TiendaFisica, null, null, Hoy).EsExitoso.ShouldBeTrue();

        venta.FechaAcordada.ShouldBeNull();
    }
}
