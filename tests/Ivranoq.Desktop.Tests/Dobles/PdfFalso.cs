using Ivranoq.Application.Caja;
using Ivranoq.Desktop.Caja;

namespace Ivranoq.Desktop.Tests.Dobles;

internal sealed class PdfFalso : IDocumentoDeCaja
{
    public List<(DiaDeCaja Caja, string Ruta)> Guardados { get; } = [];

    public SistemaFalso Sistema { get; } = new();

    public Exception? Error { get; set; }

    public Task Demora { get; set; } = Task.CompletedTask;

    public RegistroFalso<CierreEnPdf> Registro { get; } = new();

    public CierreEnPdf Cierre(DialogosFalsos dialogos) => new(this, dialogos, Sistema, Registro);

    public async Task GuardarAsync(DiaDeCaja caja, string ruta, CancellationToken cancellationToken = default)
    {
        Guardados.Add((caja, ruta));
        await Demora;
        if (Error is not null)
        {
            throw Error;
        }
    }
}
