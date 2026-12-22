using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Compras;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Productos;

namespace Ledger.Desktop.Compras;

// ConCargos: lo que cuesta cada una con su parte del envío. Nulo si la compra no tuvo cargos.
public sealed record LineaComprada(LineaDetalle Linea, string? ConCargos, string? RutaMiniatura, string? RutaImagen)
{
    // "20 × $ 52.000".
    public string Cuenta => $"{Linea.Cantidad:N0} × {FormatoMoneda.Formatear(Linea.CostoUnitario)}";
}

// Panel derecho de "Compras": la compra elegida.
public sealed partial class DetalleCompraViewModel(
    IServicioDeCompras compras, IAlmacenDeImagenes imagenes, IDialogos dialogos, TimeProvider reloj) : ObservableObject
{
    private readonly TurnoDeConsulta _turnos = new();

    // Se anuló: la lista y los totales deben refrescarse.
    public event EventHandler? Cambio;

    // La última que se pidió ver. La que se ve es Compra: mientras se lee la pedida, son distintas.
    public Guid? CompraPedida { get; private set; }

    public Aviso Aviso { get; } = new();

    public ObservableCollection<LineaComprada> Lineas { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HayCompra), nameof(PuedeAnularse), nameof(HayCargos), nameof(Momento), nameof(Unidades), nameof(Anulacion),
        nameof(MotivoDeAnulacion))]
    public partial CompraDetalle? Compra { get; private set; }

    public bool HayCompra => Compra is not null;

    public bool PuedeAnularse => Compra is { Anulada: false };

    public bool HayCargos => Compra is { CargosAdicionales: > 0 };

    public string Momento =>
        Compra is null ? string.Empty : $"{FechasEnTexto.DiaCompleto(Compra.Fecha, Hoy)}, compra N° {Compra.Numero}";

    public string Unidades => Compra is null ? string.Empty : GrupoDeBodega.EnUnidades(Compra.Unidades);

    public string Anulacion =>
        Compra?.FechaAnulacion is { } fecha ? $"Anulada · {FechasEnTexto.Momento(fecha, Hoy)}" : string.Empty;

    public string MotivoDeAnulacion =>
        Compra?.MotivoAnulacion is { } motivo
            ? $"{motivo}{(".?!…".Contains(motivo[^1]) ? null : ".")} Las unidades salieron del inventario."
            : string.Empty;

    private DateOnly Hoy => DateOnly.FromDateTime(reloj.GetLocalNow().Date);

    public async Task CargarAsync(Guid? compraId)
    {
        int turno = _turnos.Pedir();
        CompraPedida = compraId;
        if (compraId is not Guid id)
        {
            // El aviso se queda: al anular, la compra puede salir de la lista y es lo único que lo confirma.
            Mostrar(null);
            return;
        }

        // Volver a leer la misma no borra el aviso de lo que se acaba de hacer con ella.
        if (id != Compra?.Id)
        {
            Aviso.Ocultar();
        }

        try
        {
            var compra = await compras.ObtenerAsync(id);
            if (_turnos.EsVigente(turno))
            {
                Mostrar(compra);
            }
        }
        catch when (_turnos.EsVigente(turno))
        {
            // Sin esto, al refrescar la lista parecería que ya se pidió y no se volvería a intentar.
            CompraPedida = null;
            throw;
        }
    }

    // Un solo cuadro pide el motivo y confirma. Que no esté en blanco lo revisa el dominio.
    [RelayCommand]
    private async Task AnularAsync()
    {
        if (Compra is not { Anulada: false } compra)
        {
            return;
        }

        string? motivo = await dialogos.PedirTextoAsync(
            "Anular compra",
            $"Las unidades de la compra N° {compra.Numero} saldrán del inventario y la compra dejará de contar en los totales. "
                + "No se puede deshacer. ¿Por qué se anula?",
            "Anular compra");
        if (motivo is null)
        {
            return;
        }

        var resultado = await compras.AnularAsync(compra.Id, motivo);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        Aviso.MostrarExito($"Compra N° {compra.Numero} anulada. Las unidades salieron del inventario.");
        try
        {
            if (CompraPedida == compra.Id)
            {
                await CargarAsync(compra.Id);
            }
        }
        finally
        {
            Cambio?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Mostrar(CompraDetalle? compra)
    {
        Compra = compra;
        Lineas.Reemplazar(compra?.Lineas.Select(CrearLinea) ?? []);
    }

    private LineaComprada CrearLinea(LineaDetalle linea) => new(
        linea,
        HayCargos ? $"Con los cargos, cada una sale en {FormatoMoneda.FormatearPromedio(linea.CostoUnitarioFinal)}" : null,
        linea.ImagenId is { } miniatura ? imagenes.RutaMiniatura(miniatura) : null,
        linea.ImagenId is { } imagen ? imagenes.RutaDetalle(imagen) : null);
}
