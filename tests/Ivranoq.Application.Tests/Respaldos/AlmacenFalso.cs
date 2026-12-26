using System.Globalization;
using System.Text.RegularExpressions;
using Ivranoq.Application.Respaldos;
using Ivranoq.Domain.Common;

namespace Ivranoq.Application.Tests.Respaldos;

internal sealed class AlmacenFalso(string carpeta) : IAlmacenDeRespaldos
{
    private readonly Dictionary<string, DateTime> _archivos = [];

    public List<string> Creados { get; } = [];

    public string? Restaurado { get; private set; }

    public bool CreadoAntesDeRestaurar { get; private set; }

    public string CarpetaPropia => carpeta;

    public Task<string> CrearAsync(string archivoZip, CancellationToken cancellationToken)
    {
        if (FallaAlCrear is not null && FallasAlCrear-- > 0)
        {
            throw FallaAlCrear;
        }

        Creados.Add(archivoZip);
        string momento = Regex.Match(Path.GetFileName(archivoZip), @"\d{4}-\d{2}-\d{2}(_\d{4})?").Value;
        _archivos[archivoZip] = DateTime.ParseExact(
            momento, ["yyyy-MM-dd", "yyyy-MM-dd_HHmm"], CultureInfo.InvariantCulture, DateTimeStyles.None);
        return Task.FromResult(archivoZip);
    }

    public bool Danado { get; set; }

    public Exception? FallaAlCrear { get; set; }

    public int FallasAlCrear { get; set; } = int.MaxValue;

    public Exception? FallaAlValidar { get; set; }

    public Exception? FallaAlRestaurar { get; set; }

    public Task<IReadOnlyList<ArchivoDeRespaldo>> ListarAsync(string carpetaDeRespaldos, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ArchivoDeRespaldo>>(
            [.. _archivos.Where(a => a.Key.StartsWith(carpetaDeRespaldos, StringComparison.Ordinal))
                .Select(a => new ArchivoDeRespaldo(a.Key, a.Value, 100))]);

    public Task<Resultado> ValidarAsync(string archivoZip, CancellationToken cancellationToken) =>
        FallaAlValidar is not null
            ? Task.FromException<Resultado>(FallaAlValidar)
            : Task.FromResult(Danado ? Resultado.Fallo("Ese archivo no es un respaldo de Ivranoq o está dañado.") : Resultado.Exito());

    public Task RestaurarAsync(string archivoZip, CancellationToken cancellationToken)
    {
        if (FallaAlRestaurar is not null)
        {
            throw FallaAlRestaurar;
        }

        CreadoAntesDeRestaurar = Creados.Count > 0;
        Restaurado = archivoZip;
        return Task.CompletedTask;
    }

    public void Eliminar(string archivoZip) => _archivos.Remove(archivoZip);
}
