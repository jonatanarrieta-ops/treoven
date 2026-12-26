using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Tests.Dobles;

internal sealed class SistemaFalso : IAccionesDelSistema
{
    public bool Reiniciado { get; private set; }

    public List<string> Abiertos { get; } = [];

    public Exception? ErrorAlAbrir { get; set; }

    public List<string> Mostrados { get; } = [];

    public Exception? ErrorAlMostrar { get; set; }

    public List<string> Copiados { get; } = [];

    public Exception? ErrorAlCopiar { get; set; }

    public void AbrirCarpeta(string carpeta)
    {
    }

    public void AbrirArchivo(string ruta)
    {
        if (ErrorAlAbrir is not null)
        {
            throw ErrorAlAbrir;
        }

        Abiertos.Add(ruta);
    }

    public void MostrarEnLaCarpeta(string ruta)
    {
        if (ErrorAlMostrar is not null)
        {
            throw ErrorAlMostrar;
        }

        Mostrados.Add(ruta);
    }

    public void CopiarArchivo(string ruta)
    {
        if (ErrorAlCopiar is not null)
        {
            throw ErrorAlCopiar;
        }

        Copiados.Add(ruta);
    }

    public void Reiniciar() => Reiniciado = true;
}
