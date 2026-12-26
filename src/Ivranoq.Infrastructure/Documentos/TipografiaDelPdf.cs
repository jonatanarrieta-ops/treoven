using MigraDoc;
using PdfSharp.Fonts;

namespace Ivranoq.Infrastructure.Documentos;

// Pedir cualquier otra letra es un error. PDFsharp la buscaría en Windows y el PDF saldría distinto en cada computador.
public sealed class TipografiaDelPdf : IFontResolver
{
    public const string Normal = "IBM Plex Sans";

    public const string Media = "IBM Plex Sans Medium";

    private static readonly TipografiaDelPdf Unica = new();

    private TipografiaDelPdf()
    {
    }

    // PDFsharp guarda un solo FontResolver para todo el programa y no deja cambiarlo después de usarlo.
    public static void Registrar()
    {
        if (GlobalFontSettings.FontResolver != Unica)
        {
            // MigraDoc pide siempre la letra con la que escribiría sus propios errores, aunque no la use.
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
