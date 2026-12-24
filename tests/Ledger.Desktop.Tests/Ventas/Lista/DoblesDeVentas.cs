using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Domain.Common;
using Ledger.Domain.Ventas;
using static Ledger.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ledger.Desktop.Tests.Ventas.Lista;

internal static class DatosDeVentas
{
    public static readonly DateOnly FechaAcordada = new(2026, 12, 24);
    public static readonly Guid VentaUno = Guid.CreateVersion7();
    public static readonly Guid VentaDos = Guid.CreateVersion7();
    public static readonly Guid PagoCinco = Guid.CreateVersion7();
    public static readonly Guid Tienda = Guid.CreateVersion7();
    public static readonly Guid Efectivo = Guid.CreateVersion7();
    public static readonly Guid Transferencia = Guid.CreateVersion7();

    public static VentaResumen Venta(DateTime fecha, decimal bruto, bool anulada = false, int numero = 1) =>
        new(Guid.CreateVersion7(), numero, fecha, null, "Tienda física", CondicionDePago.Contado, "Termo", bruto, 0m, 0m, anulada,
            [new ProductoDeMuestra("Termo", null)]);

    // Anotado el mismo día de su fecha.
    public static PagoRegistrado PagoVigente(Guid id, DateTime fecha, decimal monto, string metodo, Guid metodoId) =>
        new(id, fecha, fecha, monto, metodo, metodoId, false, null, null);
}

internal sealed class ConsultaFalsa : IServicioDeConsultaDeVentas
{
    public FiltroVentas? UltimoFiltro { get; private set; }

    private readonly List<TaskCompletionSource<ResultadoDeVentas>> _pendientes = [];

    private readonly List<(TaskCompletionSource<VentaDetalle?> Respuesta, VentaDetalle Venta)> _detallesPendientes = [];

    public int Busquedas { get; private set; }

    public int Detalles { get; private set; }

    // Deja las búsquedas sin responder hasta llamar a Responder, para cruzarlas.
    public bool Retener { get; set; }

    public bool SinResultados { get; set; }

    public bool HayVentas { get; set; } = true;

    // Deja los detalles sin responder hasta llamar a ResponderDetalle, para cruzarlos.
    public bool RetenerDetalles { get; set; }

    public int LecturasQueFallan { get; set; }

    // Cambia la venta que se lee: de contado, anulada, sin saldo...
    public Func<VentaDetalle, VentaDetalle> AlLeer { get; set; } = venta => venta;

    public decimal TotalVendido { get; set; } = 144_000m;

    public decimal PorCobrar { get; set; } = 70_000m;

    public IReadOnlyList<VentaResumen> Ventas { get; set; } =
    [
        new VentaResumen(VentaDos, 2, new DateTime(2026, 12, 14, 9, 0, 0), "Laura", "Tienda física", CondicionDePago.Credito,
            "Libreta larga × 2", 96_000m, 9_600m, 70_000m, false, [new ProductoDeMuestra("Libreta larga", "abc")]),
        new VentaResumen(VentaUno, 1, new DateTime(2026, 12, 10, 9, 0, 0), null, "WhatsApp", CondicionDePago.Contado,
            "Termo", 48_000m, 0m, 0m, false, [new ProductoDeMuestra("Termo", null)]),
    ];

    public IReadOnlyList<PagoRegistrado> Pagos { get; set; } =
        [PagoVigente(PagoCinco, new DateTime(2026, 12, 14, 9, 0, 0), 26_000m, "Efectivo", Efectivo)];

    public Task<ResultadoDeVentas> BuscarAsync(FiltroVentas filtro, CancellationToken cancellationToken = default)
    {
        UltimoFiltro = filtro;
        Busquedas++;
        if (Retener)
        {
            var pendiente = new TaskCompletionSource<ResultadoDeVentas>();
            _pendientes.Add(pendiente);
            return pendiente.Task;
        }

        return Task.FromResult(SinResultados ? new ResultadoDeVentas([], 0m, 0m, 0) : Resultado(soloUna: false));
    }

    public Task<bool> HayVentasAsync(CancellationToken cancellationToken = default) => Task.FromResult(HayVentas);

    public void Responder(int busqueda, bool soloUna) => _pendientes[busqueda].SetResult(Resultado(soloUna));

    public Task<VentaDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Detalles++;
        if (LecturasQueFallan > 0)
        {
            LecturasQueFallan--;
            throw new InvalidOperationException("No se pudo leer la venta.");
        }

        var venta = AlLeer(new VentaDetalle(
            id, id == VentaUno ? 1 : 2, new DateTime(2026, 12, 14, 9, 0, 0), "Laura", null, "Tienda física", Tienda, CondicionDePago.Credito,
            96_000m, 10m, 9_600m, 70_000m, false, null, null,
            [new LineaVendida(Guid.CreateVersion7(), "Libreta larga", 2, 48_000m, "abc")],
            Pagos,
            FechaAcordada));
        if (RetenerDetalles)
        {
            var pendiente = new TaskCompletionSource<VentaDetalle?>();
            _detallesPendientes.Add((pendiente, venta));
            return pendiente.Task;
        }

        return Task.FromResult<VentaDetalle?>(venta);
    }

    public void ResponderDetalle(int lectura) =>
        _detallesPendientes[lectura].Respuesta.SetResult(_detallesPendientes[lectura].Venta);

    private ResultadoDeVentas Resultado(bool soloUna)
    {
        return new ResultadoDeVentas(soloUna ? [Ventas[0]] : Ventas, TotalVendido, PorCobrar, 1);
    }
}

internal sealed class VentasFalsas : IServicioDeVentas
{
    public (Guid, decimal?)? ComisionCorregida { get; private set; }

    public (Guid, string?)? Anulada { get; private set; }

    public int Llamadas { get; private set; }

    public Guid? VentaEditada { get; private set; }

    public IReadOnlyList<ClienteResumen> Clientes { get; set; } = [new ClienteResumen(Guid.CreateVersion7(), "Laura", null)];

    public IReadOnlyList<OpcionDeLista> MetodosPago { get; set; } =
        [new OpcionDeLista(Efectivo, "Efectivo"), new OpcionDeLista(Transferencia, "Transferencia")];

    // Sin él, el servicio responde bien y al instante.
    public TaskCompletionSource<Resultado>? Pendiente { get; set; }

    public Task<OpcionesDeVenta> ObtenerOpcionesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new OpcionesDeVenta(
            [new CanalResumen(Tienda, "Tienda física", false)],
            MetodosPago,
            Clientes));

    public Task<Resultado> RevisarAsync(NuevaVenta datos, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<Resultado<VentaRegistrada>> RegistrarAsync(NuevaVenta datos, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<Resultado> AnularAsync(Guid id, string? motivo, CancellationToken cancellationToken = default)
    {
        Anulada = (id, motivo);
        return Responder();
    }

    public Task<Resultado> CorregirComisionAsync(Guid id, decimal? porcentaje, CancellationToken cancellationToken = default)
    {
        ComisionCorregida = (id, porcentaje);
        return Responder();
    }

    public DatosDeVentaEditados? Editada { get; private set; }

    public Task<Resultado> EditarAsync(Guid id, DatosDeVentaEditados datos, CancellationToken cancellationToken = default)
    {
        Editada = datos;
        VentaEditada = id;
        return Responder();
    }

    private Task<Resultado> Responder()
    {
        Llamadas++;
        return Pendiente?.Task ?? Task.FromResult(Resultado.Exito());
    }
}

internal sealed class CobrosFalsos : IServicioDeCobros
{
    public (Guid, decimal, Guid, DateOnly)? Abono { get; private set; }

    public (Guid, Guid, string?)? AbonoAnulado { get; private set; }

    public int Llamadas { get; private set; }

    public Guid? Saldada { get; private set; }

    public string? Error { get; set; }

    // Sin él, el servicio responde bien y al instante.
    public TaskCompletionSource<Resultado>? Pendiente { get; set; }

    public Task<Resultado> RegistrarAbonoAsync(
        Guid ventaId, decimal monto, Guid metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default)
    {
        if (Error is not null)
        {
            return Task.FromResult(Resultado.Fallo(Error));
        }

        Abono = (ventaId, monto, metodoPagoId, fecha);
        return Responder();
    }

    public Task<Resultado> SaldarAsync(Guid ventaId, Guid metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default)
    {
        Saldada = ventaId;
        return Responder();
    }

    public Task<Resultado> AnularAbonoAsync(Guid ventaId, Guid pagoId, string? motivo, CancellationToken cancellationToken = default)
    {
        AbonoAnulado = (ventaId, pagoId, motivo);
        return Responder();
    }

    private Task<Resultado> Responder()
    {
        Llamadas++;
        return Pendiente?.Task ?? Task.FromResult(Resultado.Exito());
    }
}

internal class RelojFijo(DateTimeOffset ahora) : TimeProvider
{
    private static readonly TimeZoneInfo Colombia =
        TimeZoneInfo.CreateCustomTimeZone("Colombia", TimeSpan.FromHours(-5), "Colombia", "Colombia");

    public DateTimeOffset Ahora { get; set; } = ahora;

    public override TimeZoneInfo LocalTimeZone => Colombia;

    public override DateTimeOffset GetUtcNow() => Ahora.ToUniversalTime();
}

internal sealed class ImagenesFalsas : IAlmacenDeImagenes
{
    public Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken) => throw new NotSupportedException();

    public void Eliminar(string imagenId) => throw new NotSupportedException();

    public string RutaDetalle(string imagenId) => $"detalle/{imagenId}.jpg";

    public string RutaMiniatura(string imagenId) => $"miniaturas/{imagenId}.jpg";
}
