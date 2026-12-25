using Ledger.Domain.Balance;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Ledger.Domain.Gastos;
using Ledger.Domain.Inventario;
using Ledger.Domain.Ventas;
using Ledger.Infrastructure.Imagenes;
using Ledger.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ledger.Infrastructure.Tests.Persistencia;

public sealed class CompatibilidadTests(RespaldoDeLa100 respaldo) : IClassFixture<RespaldoDeLa100>, IDisposable
{
    private static readonly DateOnly Veintitres = new(2026, 12, 23);
    private static readonly DateOnly Veinticuatro = new(2026, 12, 24);

    // Al agregar una tabla se anota aquí, con las filas que le ponga su migración.
    private static readonly Dictionary<string, int> FilasPorTabla = new()
    {
        ["Acceso"] = 1,
        ["BalanceGuardado"] = 1,
        ["CajaDiaria"] = 1,
        ["CanalVenta"] = 4,
        ["Categoria"] = 9,
        ["Cliente"] = 1,
        ["Compra"] = 2,
        ["CompraLinea"] = 2,
        ["ConfiguracionNegocio"] = 1,
        ["Gasto"] = 2,
        ["MetodoPago"] = 6,
        ["MovimientoDeCaja"] = 2,
        ["MovimientoInventario"] = 14,
        ["Pago"] = 6,
        ["Presentacion"] = 2,
        ["Producto"] = 2,
        ["Proveedor"] = 2,
        ["Venta"] = 4,
        ["VentaLinea"] = 5,
    };

    // El número es lo que queda guardado. Agregar un valor al final no daña nada; cambiar uno de estos, sí.
    private static readonly Dictionary<Type, string> NumerosGuardados = new()
    {
        [typeof(CondicionDePago)] = "Contado=1 Credito=2",
        [typeof(FormatoDeRecibo)] = "Tirilla=1 MediaCarta=2",
        [typeof(Paleta)] = "Petroleo=1 Indigo=2 Bosque=3 Vino=4 Ambar=5 Carbon=6",
        [typeof(TipoDeMovimientoDeCaja)] = "Entrada=1 Retiro=2",
        [typeof(TipoGasto)] = "Fijo=1 Variable=2",
        [typeof(TipoMovimiento)] = "StockInicial=1 EntradaCompra=2 SalidaVenta=3 DevolucionAnulacionVenta=4 "
            + "ReversionAnulacionCompra=5 AjustePositivo=6 AjusteNegativo=7 AjusteDeCosto=8",
    };

    private readonly LedgerDbContext _contexto = respaldo.Abrir();

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public void Dispose() => _contexto.Dispose();

    [Fact]
    public async Task UnRespaldoDeLa100_SeRestauraCompleto()
    {
        respaldo.Validacion.EsExitoso.ShouldBeTrue();
        (await _contexto.Database.GetPendingMigrationsAsync(Cancelacion)).ShouldBeEmpty();

        var filas = new Dictionary<string, int>();
        await _contexto.Database.OpenConnectionAsync(Cancelacion);
        foreach (string tabla in _contexto.Model.GetEntityTypes().Select(t => t.GetTableName()!).Distinct())
        {
            await using var orden = _contexto.Database.GetDbConnection().CreateCommand();
            orden.CommandText = $"SELECT COUNT(*) FROM \"{tabla}\"";
            filas[tabla] = Convert.ToInt32(await orden.ExecuteScalarAsync(Cancelacion), null);
        }

        filas.OrderBy(f => f.Key).ShouldBe(FilasPorTabla.OrderBy(f => f.Key));
    }

    [Fact]
    public void LosNumerosGuardadosDeCadaLista_NoCambian()
    {
        var guardados = _contexto.Model.GetEntityTypes().SelectMany(t => t.GetProperties())
            .Select(p => Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType).Where(t => t.IsEnum).Distinct();

        guardados.ShouldBe(NumerosGuardados.Keys, ignoreOrder: true);
        foreach (var (tipo, esperados) in NumerosGuardados)
        {
            string.Join(' ', Enum.GetValues(tipo).Cast<object>().Select(v => $"{v}={(int)v}")).ShouldStartWith(esperados);
        }
    }

    [Fact]
    public async Task Ventas_ConservanClienteCanalComisionYSaldo()
    {
        var ventas = await _contexto.Ventas.Include(v => v.Cliente).OrderBy(v => v.Numero).ToListAsync(Cancelacion);
        var canales = await _contexto.CanalesVenta.ToDictionaryAsync(c => c.Id, Cancelacion);

        ventas.Select(v => (v.Numero, v.Fecha, v.Condicion, v.TotalBruto.Valor, v.Saldo.Valor, v.Anulada)).ShouldBe(
        [
            (1, ALas(9), CondicionDePago.Contado, 90_000m, 0m, false),
            (2, ALas(10), CondicionDePago.Credito, 105_000m, 50_000m, false),
            (3, ALas(11), CondicionDePago.Contado, 20_000m, 0m, true),
            (4, ALas(13), CondicionDePago.Contado, 34_000m, 0m, false),
        ]);
        ventas.Select(v => (canales[v.CanalVentaId].Nombre, canales[v.CanalVentaId].EsVirtual, v.PorcentajeComision.Valor, v.Comision.Valor))
            .ShouldBe([("Tienda", false, 0m, 0m), ("Tienda", false, 0m, 0m), ("Tienda", false, 0m, 0m), ("Domicilios de prueba", true, 12.5m, 4_250m)]);
        (ventas[2].FechaAnulacion, ventas[2].MotivoAnulacion).ShouldBe((ALas(12), "Se cobró dos veces"));
        ventas[1].FechaAcordada.ShouldBe(new DateOnly(2027, 1, 13));
        var cliente = ventas[1].Cliente.ShouldNotBeNull();
        (cliente.Nombre, cliente.NombreBusqueda, cliente.Contacto, cliente.FechaCreacion)
            .ShouldBe(("Cliente de prueba", "cliente de prueba", "cliente@example.com", ALas(10)));
    }

    [Fact]
    public async Task LineasYPagos_ConservanPrecioCostoYMetodo()
    {
        var ventas = await _contexto.Ventas.Include(v => v.Lineas).Include(v => v.Pagos).AsSplitQuery()
            .OrderBy(v => v.Numero).ToListAsync(Cancelacion);
        var metodos = await _contexto.MetodosPago.ToDictionaryAsync(m => m.Id, Cancelacion);

        ventas.SelectMany(v => v.Lineas.OrderBy(l => l.Id).Select(l =>
            (v.Numero, l.NombreProducto, l.Cantidad, l.PrecioUnitario.Valor, l.CostoUnitario.Valor))).ShouldBe(
        [
            (1, "Camiseta azul", 2, 35_000m, 21_200m),
            (1, "Gorra negra", 1, 20_000m, 12_500m),
            (2, "Camiseta azul", 3, 35_000m, 21_200m),
            (3, "Gorra negra", 1, 20_000m, 12_500m),
            (4, "Camiseta azul", 1, 34_000m, 21_200m),
        ]);
        var pagos = ventas.SelectMany(v => v.Pagos.OrderBy(p => p.Id).Select(p => (v.Numero, Pago: p))).ToList();
        pagos.Select(p => (p.Numero, metodos[p.Pago.MetodoPagoId].Nombre, p.Pago.Monto.Valor, p.Pago.EnEfectivo, p.Pago.Fecha, p.Pago.Anulado))
            .ShouldBe(
            [
                (1, "Efectivo", 90_000m, true, ALas(9), false),
                (2, "Nequi", 25_000m, false, ALas(10), false),
                (2, "Efectivo", 30_000m, true, ALas(15), false),
                (2, "Nequi", 10_000m, false, ALas(15), true),
                (3, "Efectivo", 20_000m, true, ALas(11), false),
                (4, "Bono de prueba", 34_000m, false, ALas(13), false),
            ]);
        var anulado = pagos.Single(p => p.Pago.Anulado).Pago;
        (anulado.FechaAnulacion, anulado.MotivoAnulacion).ShouldBe((ALas(16), "Era de otro cliente"));
        metodos.Values.Where(m => m.EsEfectivo).Select(m => m.Nombre).ShouldBe(["Efectivo"]);
    }

    [Fact]
    public async Task ComprasYGastos_ConservanProveedorCostosYFechas()
    {
        var compras = await _contexto.Compras.Include(c => c.Proveedor).Include(c => c.Lineas).OrderBy(c => c.Numero).ToListAsync(Cancelacion);
        var gastos = await _contexto.Gastos.Include(g => g.Proveedor).OrderBy(g => g.Registrado).ToListAsync(Cancelacion);

        compras.Select(c => (c.Numero, c.Fecha, c.Nota, c.CargosAdicionales.Valor, c.Anulada, c.MotivoAnulacion)).ShouldBe(
            [(1, Veintitres, "Pedido de prueba", 1_200m, false, null), (2, Veintitres, null, 0m, true, "Pedido repetido")]);
        compras.Select(c => (c.Proveedor.Nombre, c.Proveedor.Contacto)).Distinct()
            .ShouldBe([("Proveedor de prueba", "proveedor@example.com")]);
        compras.Select(c => c.Lineas.Single()).Select(l =>
            (l.Cantidad, l.CostoUnitario.Valor, l.CostoUnitarioFinal.Valor, l.CostoAnterior.Valor, l.CostoResultante.Valor)).ShouldBe(
            [(6, 23_000m, 23_200m, 20_000m, 21_200m), (4, 12_000m, 12_000m, 12_000m, 12_000m)]);
        gastos.Select(g => (g.Tipo, g.Concepto, g.Fecha, g.Valor.Valor, g.Proveedor?.Nombre, g.Nota, g.DeCaja)).ShouldBe(
        [
            (TipoGasto.Fijo, "Arriendo", Veintitres, 800_000m, "Arrendador de prueba", "Mes de diciembre", false),
            (TipoGasto.Variable, "Bolsas", Veinticuatro, 15_000m, null, null, true),
        ]);
    }

    [Fact]
    public async Task ProductosEInventario_ConservanStockCostoYMovimientos()
    {
        var productos = await _contexto.Productos.Include(p => p.Presentaciones).OrderBy(p => p.Nombre).ToListAsync(Cancelacion);
        var categoria = await _contexto.Categorias.SingleAsync(c => c.Nombre == "Categoría de prueba", Cancelacion);
        var movimientos = await _contexto.MovimientosInventario.OrderBy(m => m.Id).ToListAsync(Cancelacion);

        productos.Select(p => (p.Nombre, p.Codigo, p.CategoriaId, p.StockActual, p.StockMinimo, p.Costo.Valor, p.PrecioVenta.Valor, p.Activo))
            .ShouldBe(
            [
                ("Camiseta azul", "CAM-1", categoria.Id, 11, 3, 21_200m, 35_000m, true),
                ("Gorra negra", "GOR-1", categoria.Id, 4, 2, 12_500m, 20_000m, true),
            ]);
        movimientos.Where(m => m.PresentacionId == productos[0].PresentacionUnica.Id).Select(DatosDe).ShouldBe(
        [
            (TipoMovimiento.StockInicial, 10, 10, 20_000m, null),
            (TipoMovimiento.EntradaCompra, 6, 16, 21_200m, null),
            (TipoMovimiento.AjustePositivo, 2, 18, 21_200m, "Aparecieron en la bodega"),
            (TipoMovimiento.AjusteNegativo, -1, 17, 21_200m, "Se dañó una"),
            (TipoMovimiento.SalidaVenta, -2, 15, 21_200m, null),
            (TipoMovimiento.SalidaVenta, -3, 12, 21_200m, null),
            (TipoMovimiento.SalidaVenta, -1, 11, 21_200m, null),
        ]);
        movimientos.Where(m => m.PresentacionId == productos[1].PresentacionUnica.Id).Select(DatosDe).ShouldBe(
        [
            (TipoMovimiento.StockInicial, 5, 5, 12_000m, null),
            (TipoMovimiento.EntradaCompra, 4, 9, 12_000m, null),
            (TipoMovimiento.ReversionAnulacionCompra, -4, 5, 12_000m, "Compra anulada: Pedido repetido"),
            (TipoMovimiento.AjusteDeCosto, 0, 5, 12_500m, null),
            (TipoMovimiento.SalidaVenta, -1, 4, 12_500m, null),
            (TipoMovimiento.SalidaVenta, -1, 3, 12_500m, null),
            (TipoMovimiento.DevolucionAnulacionVenta, 1, 4, 12_500m, "Venta anulada: Se cobró dos veces"),
        ]);

        static (TipoMovimiento, int, int, decimal, string?) DatosDe(MovimientoInventario m) =>
            (m.Tipo, m.Cantidad, m.StockResultante, m.CostoPromedioResultante.Valor, m.Motivo);
    }

    [Fact]
    public async Task CajaYBalance_ConservanSusCifras()
    {
        var caja = await _contexto.CajasDiarias.Include(c => c.Movimientos).SingleAsync(Cancelacion);
        var balance = await _contexto.BalancesGuardados.SingleAsync(Cancelacion);

        (caja.Dia, caja.Abierta, caja.Cerrada, caja.Contado?.Valor, caja.Nota).ShouldBe(
            (Veinticuatro, ALas(8), ALas(18), 134_000m, "Faltaron mil pesos"));
        caja.Cierre.ShouldBe(new CuentaDeCaja(
            Money.De(50_000m), Money.De(90_000m), Money.De(30_000m), Money.De(-15_000m), Money.De(20_000m), Money.De(-40_000m), Money.Cero));
        caja.Movimientos.OrderBy(m => m.Momento).Select(m => (m.Tipo, m.Valor.Valor, m.Motivo, m.Momento)).ShouldBe(
        [
            (TipoDeMovimientoDeCaja.Entrada, 20_000m, "Más cambio", ALas(8)),
            (TipoDeMovimientoDeCaja.Retiro, 40_000m, "Para consignar", ALas(16)),
        ]);
        (balance.Desde, balance.Hasta, balance.FechaGuardado).ShouldBe((new DateOnly(2026, 12, 1), Veinticuatro, ALas(19)));
        balance.Indicadores.ShouldBe(new IndicadoresDeBalance(
            VentasBrutas: Money.De(229_000m),
            Comisiones: Money.De(4_250m),
            CostoVendido: Money.De(139_700m),
            GastosFijos: Money.De(800_000m),
            GastosVariables: Money.De(15_000m),
            Compras: Money.De(139_200m),
            DineroRecibido: Money.De(179_000m),
            PorCobrar: Money.De(50_000m),
            UnidadesEnStock: 15,
            InventarioACosto: Money.De(283_200m),
            InventarioAPrecioDeVenta: Money.De(465_000m)));
    }

    [Fact]
    public async Task NegocioAccesoEImagenes_SeConservan()
    {
        var negocio = await _contexto.ConfiguracionesNegocio.SingleAsync(Cancelacion);
        var acceso = await _contexto.Accesos.SingleAsync(Cancelacion);
        string foto = (await _contexto.Productos.SingleAsync(p => p.ImagenId != null, Cancelacion)).ImagenId!;

        (negocio.NombreNegocio, negocio.Documento, negocio.Telefono, negocio.Direccion, negocio.MensajeDelRecibo)
            .ShouldBe(("Tienda de prueba", "Documento 123", "555 0100", "Calle de prueba 1", "Gracias por su compra"));
        (negocio.FormatoDelRecibo, negocio.Paleta, negocio.AsistenteCompletado).ShouldBe((FormatoDeRecibo.MediaCarta, Paleta.Carbon, true));
        acceso.FechaCreacion.ShouldBe(Veintitres.ToDateTime(new TimeOnly(7, 0)));
        foreach (var secreto in new[] { acceso.Contrasena, acceso.CodigoRecuperacion })
        {
            (secreto.Hash.Length > 0, secreto.Sal.Length > 0, secreto.Iteraciones > 0).ShouldBe((true, true, true));
        }

        var imagenes = new AlmacenDeImagenes(respaldo.Rutas, NullLogger<AlmacenDeImagenes>.Instance);
        File.Exists(imagenes.RutaDetalle(foto)).ShouldBeTrue();
        File.Exists(imagenes.RutaMiniatura(foto)).ShouldBeTrue();
        File.Exists(new AlmacenDeLogo(respaldo.Rutas, NullLogger<AlmacenDeLogo>.Instance).Ruta(negocio.Logo.ShouldNotBeNull())).ShouldBeTrue();
    }

    private static DateTime ALas(int hora) => Veinticuatro.ToDateTime(new TimeOnly(hora, 0));
}
