using System.Globalization;
using Ledger.Application.Compras;
using Ledger.Application.Productos;
using Ledger.Desktop.Compras;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Lista;
using Ledger.Domain.Common;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Tests.Compras;

internal sealed class ComprasFalsas : IServicioDeCompras
{
    // Las consultas de aquí no se responden hasta llamar a Responder, para poder cruzarlas.
    private readonly List<TaskCompletionSource<IReadOnlyList<CompraResumen>>> _busquedas = [];
    private readonly Dictionary<Guid, TaskCompletionSource> _esperas = [];

    // Todas las guardadas, de la más reciente a la más antigua.
    public List<CompraDetalle> Guardadas { get; } = [];

    public bool Retener { get; set; }

    public string? Error { get; set; }

    public List<FiltroCompras> Filtros { get; } = [];

    public int Detalles { get; private set; }

    public List<NuevaCompra> Registradas { get; } = [];

    // Con una tarea pendiente, se sigue guardando hasta que la prueba la termine.
    public Task Registro { get; set; } = Task.CompletedTask;

    public List<(Guid Id, string? Motivo)> Anuladas { get; } = [];

    public void Responder(int busqueda, params CompraDetalle[] compras) =>
        _busquedas[busqueda].SetResult([.. compras.Select(Resumir)]);

    // El detalle de esa compra tarda hasta que se complete lo que devuelve.
    public TaskCompletionSource RetenerDetalle(CompraDetalle compra) => _esperas[compra.Id] = new TaskCompletionSource();

    public Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OpcionDeLista>>([new(Guid.CreateVersion7(), "Temu"), new(Guid.CreateVersion7(), "Textiles del Norte")]);

    public Task<IReadOnlyList<CompraResumen>> BuscarAsync(FiltroCompras filtro, CancellationToken cancellationToken = default)
    {
        Filtros.Add(filtro);
        if (Retener)
        {
            _busquedas.Add(new TaskCompletionSource<IReadOnlyList<CompraResumen>>());
            return _busquedas[^1].Task;
        }

        return Task.FromResult<IReadOnlyList<CompraResumen>>(
            [.. Guardadas.Where(c => (filtro.IncluirAnuladas || !c.Anulada)
                && c.Proveedor.Contains(filtro.Texto ?? string.Empty, StringComparison.OrdinalIgnoreCase)).Select(Resumir)]);
    }

    public Task<bool> HayComprasAsync(CancellationToken cancellationToken = default) => Task.FromResult(Guardadas.Count > 0);

    public async Task<CompraDetalle?> ObtenerAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Detalles++;
        if (_esperas.TryGetValue(id, out var espera))
        {
            await espera.Task;
        }

        return Guardadas.SingleOrDefault(c => c.Id == id);
    }

    public async Task<Resultado<CompraRegistrada>> RegistrarAsync(NuevaCompra datos, CancellationToken cancellationToken = default)
    {
        Registradas.Add(datos);
        await Registro;
        return Error is null
            ? Resultado.Exito(new CompraRegistrada(Guid.CreateVersion7(), 13))
            : Resultado.Fallo<CompraRegistrada>(Error);
    }

    public Task<Resultado> AnularAsync(Guid id, string? motivo, CancellationToken cancellationToken = default)
    {
        Anuladas.Add((id, motivo));
        if (Error is not null)
        {
            return Task.FromResult(Resultado.Fallo(Error));
        }

        if (string.IsNullOrWhiteSpace(motivo))
        {
            return Task.FromResult(Resultado.Fallo("Escriba el motivo de la anulación."));
        }

        int indice = Guardadas.FindIndex(c => c.Id == id);
        Guardadas[indice] = Guardadas[indice] with
        {
            Anulada = true, FechaAnulacion = ComprasDePrueba.Ahora, MotivoAnulacion = motivo,
        };
        return Task.FromResult(Resultado.Exito());
    }

    private static CompraResumen Resumir(CompraDetalle c) => new(
        c.Id, c.Numero, c.Fecha, c.Proveedor, string.Join(", ", c.Lineas.Select(l => l.Producto)), c.Unidades, c.Total, c.Anulada,
        [.. c.Lineas.Take(3).Select(l => new ProductoDeMuestra(l.Producto, l.ImagenId))]);
}

internal sealed class VentanasFalsas(ComprasFalsas compras) : IVentanasDeCompras
{
    // Lo que se guarda en la ventana; nulo = se cancela.
    public CompraDetalle? Nueva { get; set; }

    public int Abiertas { get; private set; }

    public Task<int?> RegistrarAsync()
    {
        Abiertas++;
        if (Nueva is not null)
        {
            compras.Guardadas.Insert(0, Nueva);
        }

        return Task.FromResult(Nueva?.Numero);
    }
}

// La pantalla de Compras con todo lo que necesita, en la tienda de la plantilla: hoy es martes 22 de diciembre.
internal sealed class ComprasDePrueba
{
    private readonly RelojFijo _reloj = new(new DateTimeOffset(Ahora, TimeSpan.FromHours(-5)));
    private ComprasViewModel? _viewModel;

    public ComprasDePrueba()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        Ventanas = new VentanasFalsas(Servicio);
        Detalle = new DetalleCompraViewModel(Servicio, new ImagenesFalsas(), Dialogos, _reloj);
    }

    public static DateTime Ahora { get; } = new(2026, 12, 22, 10, 20, 0);

    public ComprasFalsas Servicio { get; } = new();

    public DialogosFalsos Dialogos { get; } = new();

    public VentanasFalsas Ventanas { get; }

    public DetalleCompraViewModel Detalle { get; }

    // Solo si se pide: en cuanto existe, el detalle muestra lo que haya elegido en la lista.
    public ComprasViewModel ViewModel =>
        _viewModel ??= new ComprasViewModel(Servicio, Detalle, Ventanas, new ImagenesFalsas(), _reloj);

    // Las cinco de la plantilla: tres de diciembre y dos de noviembre, la última anulada.
    public ComprasDePrueba ConLasDeLaPlantilla()
    {
        Servicio.Guardadas.AddRange(
        [
            Compra(12, new(2026, 12, 21), "Textiles del Norte", 48_000m,
                Linea("Jean clásico azul", 20, 52_000m, 53_629.24m, "jean"), Linea("Bermuda drill", 12, 41_000m, 42_284.60m)),
            Compra(11, new(2026, 12, 12), "Calzado Rionegro", 0m, Linea("Sandalia cuero", 10, 48_000m), Linea("Zapato casual", 10, 78_000m)),
            Compra(10, new(2026, 12, 2), "Accesorios Medina", 0m, Linea("Gorra plana", 20, 14_000m), Linea("Gafas de sol", 10, 14_000m)),
            Compra(9, new(2026, 11, 20), "Textiles del Norte", 0m, Linea("Saco con capota", 15, 46_000m), Linea("Camiseta básica", 20, 17_500m)),
            Anulada(Compra(8, new(2026, 11, 5), "Calzado Rionegro", 0m, Linea("Zapato casual", 5, 78_000m))),
        ]);
        return this;
    }

    public CompraDetalle Numero(int numero) => Servicio.Guardadas.Single(c => c.Numero == numero);

    public void Elegir(int numero) => ViewModel.CompraSeleccionada = ViewModel.Compras.Single(f => f.Compra.Numero == numero);

    public void ConfirmaElRegistroDe(int numero)
    {
        Detalle.Aviso.EstaVisible.ShouldBeTrue();
        Detalle.Aviso.Severidad.ShouldBe(InfoBarSeverity.Success);
        Detalle.Aviso.Mensaje.ShouldBe($"Compra N° {numero} registrada.");
    }

    public static CompraDetalle Compra(int numero, DateOnly fecha, string proveedor, decimal cargos, params LineaDetalle[] lineas) =>
        new(Guid.CreateVersion7(), numero, fecha, proveedor, null, null, cargos, false, null, null, lineas);

    public static CompraDetalle Anulada(CompraDetalle compra) => compra with
    {
        Anulada = true, FechaAnulacion = new DateTime(2026, 11, 6, 9, 5, 0), MotivoAnulacion = "Se registró dos veces",
    };

    public static LineaDetalle Linea(string producto, int cantidad, decimal costo, decimal? final = null, string? imagen = null) =>
        new(producto, cantidad, costo, final ?? costo, imagen);
}
