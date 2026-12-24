using Ledger.Application.Ventas;
using Ledger.Domain.Configuracion;

namespace Ledger.Infrastructure.Tests.Documentos;

// Que todo quepa en el papel: márgenes, alto de la tirilla y lo que pasa a otra hoja.
public sealed class MedidasDelReciboTests : PruebasDeRecibo
{
    private const decimal Billones = 999_999_999_999m;

    private static readonly string[] Cuentas = ["Total$", "Abonóenefectivo", "Eseabono", "Quedadebiendo", "Parapagarel"];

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

    [Theory]
    [InlineData(400, 100, 120, 30)]
    [InlineData(400, 50, 120, 15)]
    [InlineData(200, 100, 80, 40)]
    [InlineData(100, 100, 40, 40)]
    [InlineData(100, 400, 10, 40)]
    public async Task Tirilla_CentraElLogoSinDejarHueco(int ancho, int alto, double anchoDibujado, double altoDibujado)
    {
        Logo = CrearLogo(ancho, alto);

        var hoja = (await GuardarAsync(Contado, Tirilla)).Hojas[0];

        var logo = hoja.Dibujadas.ShouldHaveSingleItem();
        logo.Ancho.ShouldBe(anchoDibujado, tolerance: 0.1);
        logo.Alto.ShouldBe(altoDibujado, tolerance: 0.1);
        (logo.X + (logo.Ancho / 2)).ShouldBe(hoja.Ancho / 2, tolerance: 0.5);
        (logo.Y + logo.Alto).ShouldBe(hoja.Alto - 16, tolerance: 0.5);

        // Seis puntos y el alto de las letras.
        (logo.Y - hoja.Textos.First(t => t.Texto == "Moda").Y).ShouldBeInRange(16, 22);
    }

    [Theory]
    [InlineData(400, 100, 40, 10)]
    [InlineData(100, 400, 10, 40)]
    public async Task MediaCarta_ElLogoVaEnSuCuadroDe40(int ancho, int alto, double anchoDibujado, double altoDibujado)
    {
        Logo = CrearLogo(ancho, alto);

        var hoja = (await GuardarAsync(Contado, MediaCarta)).Hojas[0];

        var logo = hoja.Dibujadas.ShouldHaveSingleItem();
        logo.Ancho.ShouldBe(anchoDibujado, tolerance: 0.1);
        logo.Alto.ShouldBe(altoDibujado, tolerance: 0.1);
        double margen = 14 * 72 / 25.4;
        (logo.X + (logo.Ancho / 2)).ShouldBe(margen + 20, tolerance: 0.5);
        (logo.Y + (logo.Alto / 2)).ShouldBe(hoja.Alto - margen - 20, tolerance: 0.5);
    }

    // Con cada cantidad, las cuentas caen en otro sitio de la hoja: en alguna quedaban partidas.
    [Fact]
    public async Task MediaCarta_LasCuentasVanEnUnaSolaHoja()
    {
        for (int cuantos = 1; cuantos <= 20; cuantos++)
        {
            LasCuentasVanJuntas(await GuardarAsync(ACredito(cuantos), MediaCarta), $"{cuantos} productos");
        }
    }

    [Fact]
    public async Task Tirilla_EnElTope_LasCuentasVanEnUnaSolaHoja()
    {
        int partidas = 0;
        for (int cuantos = 396; cuantos <= 401; cuantos++)
        {
            var pdf = await GuardarAsync(ACredito(cuantos), Tirilla);
            LasCuentasVanJuntas(pdf, $"{cuantos} productos");
            pdf.Hojas.ShouldAllBe(h => h.Alto <= 14_000 && FueraDelMargen(h, Tirilla).Count == 0);
            partidas += pdf.Paginas > 1 ? 1 : 0;
        }

        partidas.ShouldBeInRange(1, 5, "Estas cantidades deben pasar por el tope");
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

    [Theory]
    [InlineData(false, "Recibo de venta N° 13")]
    [InlineData(true, "Recibo de abono N° 9-1")]
    public async Task MediaCarta_DesdeLaSegundaHoja_DiceDeQueReciboEs(bool abono, string titulo)
    {
        var recibo = abono
            ? Abono with { Cliente = new string('W', 120), Metodo = new string('W', 60), Anulacion = new(Abono.Fecha, new string('W', 200)) }
            : ConProductos(60);
        Negocio = Negocio with { Recibo = Negocio.Recibo with { Direccion = new string('W', 200) } };
        string esperado = PdfLeido.SinEspacios($"Moda Urbana · {titulo}");

        var pdf = await GuardarAsync(recibo, MediaCarta);

        pdf.Paginas.ShouldBeGreaterThan(1);
        pdf.Hojas[0].EnOrdenDeLectura.ShouldNotContain("·");
        foreach (var hoja in pdf.Hojas.Skip(1))
        {
            hoja.EnOrdenDeLectura.ShouldStartWith(esperado);
            var moda = hoja.Textos.Single(t => t.Texto == "Moda");
            (moda.Tamano, moda.Color).ShouldBe((8.25, "0.267 0.267 0.267"));
        }

        pdf.Hojas.ShouldAllBe(h => h.EnOrdenDeLectura.EndsWith(PdfLeido.SinEspacios(NoEsFactura), StringComparison.Ordinal));
        pdf.Hojas.ShouldAllBe(h => FueraDelMargen(h, MediaCarta).Count == 0 && Tapados(h).Count == 0);
    }

    [Fact]
    public async Task MediaCarta_ConElNombreMasLargo_LaSegundaHojaNoSeTapaYDiceSiEstaAnulado()
    {
        Negocio = Negocio with { NombreNegocio = new string('W', 120) };

        foreach (var recibo in new[] { ConProductos(60), ConProductos(60) with { Anulacion = Anulado.Anulacion } })
        {
            var pdf = await GuardarAsync(recibo, MediaCarta);

            pdf.Paginas.ShouldBeGreaterThan(1);
            string titulo = PdfLeido.SinEspacios(
                $"{Negocio.NombreNegocio} · Recibo de venta N° 13{(recibo.Anulacion is null ? string.Empty : " · ANULADO")}");
            pdf.Hojas.Skip(1).ShouldAllBe(h => h.EnOrdenDeLectura.StartsWith(titulo + "Producto", StringComparison.Ordinal)
                || h.EnOrdenDeLectura.StartsWith(titulo + "Total", StringComparison.Ordinal));
            pdf.Hojas.ShouldAllBe(h => FueraDelMargen(h, MediaCarta).Count == 0 && Tapados(h).Count == 0);
        }
    }

    private static Recibo ConProductos(int cuantos) => Contado with
    {
        Lineas = [.. Enumerable.Range(1, cuantos).Select(i => new LineaDeRecibo($"Libreta {i:0000}", 1, 5_000m, 5_000m))],
        Total = cuantos * 5_000m,
        Pagado = cuantos * 5_000m,
    };

    private static Recibo ACredito(int cuantos) => ConProductos(cuantos) with
    {
        Pagado = 1_000m,
        Saldo = (cuantos * 5_000m) - 1_000m,
        FechaAcordada = Credito.FechaAcordada,
        PagoAnulado = Credito.Fecha,
    };

    private static void LasCuentasVanJuntas(PdfLeido pdf, string caso) =>
        pdf.Hojas.Count(h => Cuentas.Any(t => h.EnOrdenDeLectura.Contains(t, StringComparison.Ordinal))).ShouldBe(1, caso);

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
