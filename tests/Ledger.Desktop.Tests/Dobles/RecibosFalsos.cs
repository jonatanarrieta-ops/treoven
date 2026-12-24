using Ledger.Application.Ventas;
using Ledger.Desktop.Ventas.Recibos;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;

namespace Ledger.Desktop.Tests.Dobles;

internal sealed class RecibosFalsos : IServicioDeRecibos
{
    public const string Ruta = @"C:\datos\recibos\Recibo 2.pdf";

    public List<(Guid Venta, Guid? Pago, FormatoDeRecibo Formato)> Pedidos { get; } = [];

    public SistemaFalso Sistema { get; } = new();

    public ConfiguracionFalsa Configuracion { get; } = new();

    public RegistroFalso<ReciboViewModel> Registro { get; } = new();

    public Exception? Error { get; set; }

    public Resultado<string> Respuesta { get; set; } = Resultado.Exito(Ruta);

    // Lo que demora en crearse.
    public Task Demora { get; set; } = Task.CompletedTask;

    public ReciboViewModel ViewModel() => new(this, Configuracion, Sistema, Registro);

    public async Task<Resultado<string>> CrearAsync(
        Guid ventaId, Guid? pagoId, FormatoDeRecibo formato, CancellationToken cancellationToken = default)
    {
        // Como estaban al pedirlo: cada PDF puede demorar y terminar distinto.
        var (demora, error, respuesta) = (Demora, Error, Respuesta);
        Pedidos.Add((ventaId, pagoId, formato));
        await demora;
        return error is null ? respuesta : throw error;
    }
}
