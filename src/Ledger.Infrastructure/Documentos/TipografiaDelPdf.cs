using MigraDoc;
using PdfSharp.Fonts;

namespace Ledger.Infrastructure.Documentos;

// IBM Plex Sans, incrustada en el programa. Cualquier otra es un error: la buscaría en Windows y el PDF saldría distinto en cada
// computador.
public sealed class TipografiaDelPdf : IFontResolver
{
    // En negrilla es la SemiBold.
    public const string Normal = "IBM Plex Sans";

    public const string Media = "IBM Plex Sans Medium";

    private static readonly TipografiaDelPdf Unica = new();

    private TipografiaDelPdf()
    {
    }

    // PDFsharp guarda una sola para todo el programa, y no deja cambiarla después de usarla.
    public static void Registrar()
    {
        if (GlobalFontSettings.FontResolver != Unica)
        {
            // Con la que MigraDoc escribiría sus propios errores: la pide siempre, aunque no la use.
            PredefinedFontsAndChars.ErrorFontName = Normal;
            GlobalFontSettings.FontResolver = Unica;
        }
    }

    public FontResolverInfo? ResolveTypeface(string familyName, bool bold, bool italic) => (familyName, bold) switch
    {
        (Normal, false) => new("IBMPlexSans-Regular.ttf"),
        (Normal, true) => new("IBMPlexSans-SemiBold.ttf"),
        (Media, _) => new("IBMPlexSans-Medium.ttf"),
        _ => null,
    };

    public byte[]? GetFont(string faceName)
    {
        using var fuente = typeof(TipografiaDelPdf).Assembly.GetManifestResourceStream(faceName)
            ?? throw new InvalidOperationException($"Falta la fuente {faceName} en el programa.");
        var copia = new MemoryStream();
        fuente.CopyTo(copia);
        return copia.ToArray();
    }
}
