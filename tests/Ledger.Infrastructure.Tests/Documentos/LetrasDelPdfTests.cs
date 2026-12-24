using Ledger.Application.Ventas;
using Ledger.Domain.Configuracion;
using Ledger.Infrastructure.Documentos;

namespace Ledger.Infrastructure.Tests.Documentos;

// Lo que la letra incrustada no sabe dibujar saldría como un cuadro vacío: se deja por fuera.
public sealed class LetrasDelPdfTests : PruebasDeRecibo
{
    private const string Familia = "\U0001F468\u200D\U0001F469\u200D\U0001F467";
    private const string Corredora = "\U0001F3C3\U0001F3FD\u200D\u2640\uFE0F";
    private const string Bandera = "\U0001F1E8\U0001F1F4";
    private const string Regalo = "\U0001F381";
    private const string Corazon = "\u2764\uFE0F";

    [Theory]
    [InlineData("Gracias " + Regalo + " por su compra", "Gracias por su compra")]
    [InlineData(Corazon + " Gracias", "Gracias")]
    [InlineData("Gracias " + Corazon + Familia, "Gracias")]
    [InlineData("Gracias\u00A0" + Bandera + "\u00A0vuelva", "Gracias\u00A0vuelva")]
    [InlineData("Uno " + Corredora + " " + Regalo + " dos", "Uno dos")]
    [InlineData("Feliz" + Regalo + "Navidad", "FelizNavidad")]
    [InlineData("Talla 5\uFE0F\u20E3", "Talla 5")]
    [InlineData("Li \u674E", "Li")]
    [InlineData("Media \uD83D", "Media")]
    [InlineData(" " + Regalo + " ", null)]
    [InlineData(Familia, null)]
    [InlineData("\u200D", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Dibujable_QuitaLoQueLaLetraNoTiene(string? texto, string? esperado) =>
        TextoDelPdf.Dibujable(texto).ShouldBe(esperado);

    [Theory]
    [InlineData("áéíóú ÁÉÍÓÚ üÜ ñÑ ¿qué? ¡sí! 2\u00A0× $\u00A05.000 −3 N° 9 · “a” ‘b’ – — … ½ € % & @ # / (c) [d] ; : ' \"")]
    [InlineData("Dos  espacios que ya estaban")]
    [InlineData("Uno\nDos")]
    public void Dibujable_LoDemasQuedaIgual(string texto) => TextoDelPdf.Dibujable(texto).ShouldBe(texto);

    // Así llega un texto copiado de un Mac: la letra y su tilde, por separado.
    [Fact]
    public void Dibujable_LaTildeSeparada_QuedaEnSuLetra() => TextoDelPdf.Dibujable("Pin\u0303a").ShouldBe("Pi\u00F1a");

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_ConEmojis_DiceLoMismoQueSinEllos(FormatoDeRecibo formato)
    {
        Negocio = new("Moda Urbana", new DatosDelRecibo("NIT 900", "300 000 0000", "Calle 10", "Gracias por su compra", formato));
        var limpio = await GuardarAsync(Anulado with { Metodo = "Nequi" }, formato);

        Negocio = new($"{Regalo} Moda {Corazon} Urbana", new DatosDelRecibo(
            $"{Regalo} NIT 900", $"{Familia} 300 000 0000", $"Calle 10 {Bandera}", $"Gracias {Corazon} por su compra {Regalo}", formato));
        var conEmojis = await GuardarAsync(
            Anulado with
            {
                Cliente = $"Marta {Corredora} Ruiz",
                Lineas = [Anulado.Lineas[0] with { Producto = $"{Regalo} Gorra trucker" }],
                Metodo = $"Nequi {Corazon}",
                Anulacion = Anulado.Anulacion! with { Motivo = $"devolvió el producto {Regalo}" },
            },
            formato);

        conEmojis.Hojas[0].Textos.ShouldBe(limpio.Hojas[0].Textos);
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_ConTextosDeSoloEmojis_QuedaComoSinEllos(FormatoDeRecibo formato)
    {
        Negocio = new("Moda Urbana", new DatosDelRecibo(null, null, null, null, formato));
        var vacio = await GuardarAsync(Contado, formato);

        Negocio = new("Moda Urbana", new DatosDelRecibo(Regalo, Familia, Bandera, Corazon, formato));
        var conEmojis = await GuardarAsync(Contado with { Cliente = Corazon }, formato);

        conEmojis.Hojas[0].Textos.ShouldBe(vacio.Hojas[0].Textos);
        conEmojis.Alto.ShouldBe(vacio.Alto);
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_ConMetodoYMotivoDeSoloEmojis_NoDejaLaFraseAMedias(FormatoDeRecibo formato)
    {
        var anulacion = Anulado.Anulacion! with { Motivo = Regalo };

        string venta = (await GuardarAsync(Credito with { Metodo = Regalo, Anulacion = anulacion }, formato)).Texto;
        string abono = (await GuardarAsync(Abono with { Metodo = Regalo }, formato)).Texto;

        venta.ShouldContain("Abonó$50.000");
        venta.ShouldContain("El23dediciembrede2026.");
        venta.ShouldNotContain("Motivo");
        abono.ShouldContain("Abono$80.000");
    }

    // El PDF guarda los tres puntos con el número 85.
    [Theory]
    [InlineData("¿se equivocó?", "equivocó?")]
    [InlineData("¿se equivocó?.", "equivocó?")]
    [InlineData("¡era otro!", "otro!")]
    [InlineData("no volvió…", "volvió\u0085")]
    [InlineData("devolvió el producto.", "producto.")]
    [InlineData("devolvió el producto", "producto.")]
    public async Task Guardar_ElMotivoTerminaConUnSoloSigno(string motivo, string ultimaPalabra)
    {
        var pdf = await GuardarAsync(Anulado with { Anulacion = Anulado.Anulacion! with { Motivo = motivo } }, MediaCarta);

        pdf.Trozos.ShouldContain(ultimaPalabra);
    }

    // Tan ancha que se parte en trozos: cada tilde sigue con su letra y no sale ningún cuadro.
    [Fact]
    public async Task Guardar_UnaPalabraLargaConEmojis_SeParteSinCuadros()
    {
        string palabra = string.Concat(Enumerable.Repeat("Ñandú" + Familia, 20));

        var pdf = await GuardarAsync(Credito with { Cliente = palabra }, Tirilla);

        pdf.Texto.ShouldContain("Cliente:" + string.Concat(Enumerable.Repeat("Ñandú", 20)) + "Zapato");
    }
}
