using System.Buffers.Binary;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace Treoven.Infrastructure.Tests.Documentos;

// Lo que no dice de qué hoja es sale de la primera. Ancho y Alto van en milímetros.
internal sealed class PdfLeido
{
    private PdfLeido(PdfDocument pdf)
    {
        Hojas = [.. pdf.Pages.Cast<PdfPage>().Select(p => new HojaLeida(p))];
        PartesCortadas = pdf.Internals.GetAllObjects().OfType<PdfDictionary>()
            .Where(o => o.Stream is not null && o.Elements.ContainsKey("/Filter"))
            .Count(o => o.Elements["/Filter"] is not PdfName { Value: "/FlateDecode" } || !TieneCierre(o.Stream!));
    }

    public IReadOnlyList<HojaLeida> Hojas { get; }

    // Las páginas, tipografías e imágenes comprimidas a las que les falta el final, o que no se sabe revisar.
    public int PartesCortadas { get; }

    public int Paginas => Hojas.Count;

    public double Ancho => Hojas[0].Ancho * 25.4 / 72;

    public double Alto => Hojas[0].Alto * 25.4 / 72;

    public int Imagenes => Hojas[0].Imagenes;

    public IReadOnlyList<FuenteLeida> Fuentes => Hojas[0].Fuentes;

    public IReadOnlyList<string> Trozos => [.. Hojas[0].Textos.Select(t => t.Texto)];

    // Sin espacios: dónde se parte un renglón no cambia lo que dice.
    public string Texto => SinEspacios(string.Concat(Trozos));

    public string Dibujo => Hojas[0].Dibujo;

    public static PdfLeido Abrir(string ruta)
    {
        using var pdf = PdfReader.Open(ruta, PdfDocumentOpenMode.Import);
        return new PdfLeido(pdf);
    }

    // Lo comprimido termina en la suma de control de lo que tiene adentro (Adler-32).
    private static bool TieneCierre(PdfDictionary.PdfStream datos)
    {
        const uint Modulo = 65_521;
        var (a, b) = (1u, 0u);
        foreach (byte dato in datos.UnfilteredValue)
        {
            a = (a + dato) % Modulo;
            b = (b + a) % Modulo;
        }

        return BinaryPrimitives.ReadUInt32BigEndian(datos.Value.AsSpan(^4..)) == ((b << 16) | a);
    }

    public static string SinEspacios(string texto) => string.Concat(texto.Where(c => !char.IsWhiteSpace(c)));
}
