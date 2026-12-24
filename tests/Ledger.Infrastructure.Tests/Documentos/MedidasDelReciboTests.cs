using Ledger.Application.Configuracion;
using Ledger.Application.Ventas;
using Ledger.Domain.Configuracion;

namespace Ledger.Infrastructure.Tests.Documentos;

// Que todo quepa en el papel: márgenes, alto de la tirilla y lo que pasa a otra hoja.
public sealed class MedidasDelReciboTests : PruebasDeRecibo
{
    private const decimal Billones = 999_999_999_999m;

    [Theory]
    [InlineData(Tirilla, false)]
    [InlineData(Tirilla, true)]
    [InlineData(MediaCarta, false)]
    [InlineData(MediaCarta, true)]
    public async Task Guardar_ConNombresLargosYMillones_NadaSeSaleDelMargen(FormatoDeRecibo formato, bool sinEspacios)
    {
        string Largo(int letras) => sinEspacios
            ? new string('W', letras)
            : string.Concat(Enumerable.Repeat("Miscelánea ", letras))[..(letras - 1)] + "W";
        Negocio = new(Largo(120), new DatosDelRecibo(Largo(30), Largo(30), Largo(200), Largo(200), formato));
        var venta = Credito with
        {
            Numero = "123456",
            Cliente = Largo(120),
            Lineas = [.. Enumerable.Repeat(new LineaDeRecibo(Largo(120), 9_999, Billones, Billones), 3), .. Contado.Lineas],
            Total = Billones,
            Pagado = Billones,
            Metodo = Largo(60),
            Saldo = Billones,
            PagoAnulado = Credito.Fecha,
            Anulacion = new AnulacionDeRecibo(Credito.Fecha, Largo(200)),
        };
        var abono = venta with { Numero = "123456-12", Lineas = [], Abono = new(Abono.Fecha.AddYears(-1), 123_456, Billones) };

        foreach (var recibo in new[] { venta, abono })
        {
            var pdf = await GuardarAsync(recibo, formato);

            pdf.Hojas.ShouldAllBe(h => FueraDelMargen(h, formato).Count == 0 && Tapados(h).Count == 0, string.Join(
                '\n', pdf.Hojas.SelectMany(h => FueraDelMargen(h, formato).Concat(Tapados(h)))));
            string texto = string.Concat(pdf.Hojas.Select(h => PdfLeido.SinEspacios(string.Concat(h.Textos.Select(t => t.Texto)))));
            foreach (int letras in new[] { 120, 200, 60, 30 })
            {
                texto.ShouldContain(PdfLeido.SinEspacios(Largo(letras)));
            }

            pdf.Hojas.SelectMany(h => h.Textos).ShouldContain(t => PdfLeido.SinEspacios(t.Texto) == "$999.999.999.999", "Sin partirse");
        }
    }

    // Con una parte cortada, el lector de PDF de Windows deja la hoja en blanco o sin algunos textos.
    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_NoDejaPartesCortadas(FormatoDeRecibo formato)
    {
        Logo = CrearLogo();

        (await GuardarAsync(ConProductos(60), formato)).PartesCortadas.ShouldBe(0);
    }

    [Fact]
    public async Task Tirilla_MideLoDeSuContenido()
    {
        var conUno = await GuardarAsync(ConProductos(1), Tirilla);
        var conTreinta = await GuardarAsync(ConProductos(30), Tirilla);

        foreach (var pdf in new[] { conUno, conTreinta })
        {
            pdf.Paginas.ShouldBe(1);
            pdf.Ancho.ShouldBe(80, tolerance: 0.1);
            pdf.Hojas[0].Textos.Min(t => t.Y).ShouldBeInRange(10, 30, "Termina donde termina el recibo");
        }

        conTreinta.Alto.ShouldBeGreaterThan(conUno.Alto + 200);
    }

    [Fact]
    public async Task Tirilla_ConMilProductos_SigueEnOtraPagina()
    {
        var pdf = await GuardarAsync(ConProductos(1_000), Tirilla);

        pdf.Paginas.ShouldBeGreaterThan(1);
        pdf.Hojas[0].Alto.ShouldBeInRange(13_900, 14_000);
        pdf.Hojas.ShouldAllBe(h => FueraDelMargen(h, Tirilla).Count == 0);
        string texto = string.Concat(pdf.Hojas.Select(h => h.EnOrdenDeLectura));
        Enumerable.Range(1, 1_000).ShouldAllBe(i => texto.Contains($"Libreta{i:0000}", StringComparison.Ordinal));
        texto.ShouldEndWith(PdfLeido.SinEspacios(NoEsFactura));
    }

    [Fact]
    public async Task Tirilla_CentraElNombreDelNegocio()
    {
        var hoja = (await GuardarAsync(Contado, Tirilla)).Hojas[0];

        var iniciales = hoja.Textos.Single(t => t.Texto == "MU");
        ((iniciales.X + iniciales.Derecha) / 2).ShouldBe(hoja.Ancho / 2, tolerance: 1);
        double izquierda = hoja.Textos.First(t => t.Texto == "Moda").X;
        double derecha = hoja.Textos.First(t => t.Texto == "Urbana").Derecha;
        ((izquierda + derecha) / 2).ShouldBe(hoja.Ancho / 2, tolerance: 1);
    }

    [Fact]
    public async Task MediaCarta_CabeEnUnaHoja()
    {
        var pdf = await GuardarAsync(Credito, MediaCarta);

        pdf.Paginas.ShouldBe(1);
        (Math.Round(pdf.Ancho, 1), Math.Round(pdf.Alto, 1)).ShouldBe((139.7, 215.9));
    }

    [Fact]
    public async Task MediaCarta_Con60Productos_RepiteElEncabezado()
    {
        var pdf = await GuardarAsync(ConProductos(60), MediaCarta);

        pdf.Paginas.ShouldBeGreaterThan(1);
        foreach (var hoja in pdf.Hojas)
        {
            if (hoja.EnOrdenDeLectura.Contains("Libreta", StringComparison.Ordinal))
            {
                hoja.EnOrdenDeLectura.ShouldContain("ProductoCantidadPrecioSubtotal");
            }

            FueraDelMargen(hoja, MediaCarta).ShouldBeEmpty();
            Tapados(hoja).ShouldBeEmpty();
        }

        string texto = string.Concat(pdf.Hojas.Select(h => h.EnOrdenDeLectura));
        Enumerable.Range(1, 60).ShouldAllBe(i => texto.Contains($"Libreta{i:0000}", StringComparison.Ordinal));
    }

    private static Recibo ConProductos(int cuantos) => Contado with
    {
        Lineas = [.. Enumerable.Range(1, cuantos).Select(i => new LineaDeRecibo($"Libreta {i:0000}", 1, 5_000m, 5_000m))],
        Total = cuantos * 5_000m,
        Pagado = cuantos * 5_000m,
    };

    // Con medio punto de más: es lo que puede redondear el dibujante.
    private static List<string> FueraDelMargen(HojaLeida hoja, FormatoDeRecibo formato)
    {
        double margen = (formato == Tirilla ? 5 : 14) * 72 / 25.4;
        return
        [
            .. hoja.Textos
                .Where(t => t.X < margen - 0.5 || t.Derecha > hoja.Ancho - margen + 0.5 || t.Y < margen - 0.5 || t.Y > hoja.Alto - margen)
                .Select(t => $"Fuera del margen: {t}"),
        ];
    }

    private static List<string> Tapados(HojaLeida hoja) =>
    [
        .. hoja.Textos.SelectMany((t, i) => hoja.Textos.Skip(i + 1).Where(t.Tapa).Select(otro => $"Encima: {t} y {otro}")),
    ];
}
