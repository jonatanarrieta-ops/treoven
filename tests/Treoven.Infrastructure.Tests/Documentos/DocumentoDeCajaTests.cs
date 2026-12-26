using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Extensions.Logging.Abstractions;
using Treoven.Application.Caja;
using Treoven.Application.Configuracion;
using Treoven.Domain.Caja;
using Treoven.Domain.Common;
using Treoven.Domain.Configuracion;
using Treoven.Infrastructure.Documentos;

namespace Treoven.Infrastructure.Tests.Documentos;

public sealed class DocumentoDeCajaTests : IDisposable
{
    private const decimal Millones = 12_500_000m;

    private readonly string _carpeta = Directory.CreateTempSubdirectory("treoven-pdf-").FullName;

    private IdentidadDelNegocio _identidad = new("Miscelánea La Esquina", RutaDelLogo: null, Paleta.Vino);

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private string Ruta => Path.Combine(_carpeta, "Caja 2026-12-19.pdf");

    public void Dispose() => Directory.Delete(_carpeta, recursive: true);

    [Fact]
    public async Task Guardar_EscribeUnPdfDeUnaPagina()
    {
        var pdf = await GuardarAsync(Caja());

        pdf.Paginas.ShouldBe(1);
        (Math.Round(pdf.Ancho, 1), Math.Round(pdf.Alto, 1)).ShouldBe((139.7, 215.9), "Media carta vertical");
        Directory.GetFiles(_carpeta).ShouldBe([Ruta], "Sin temporales");
    }

    // Las iniciales van de últimas: se dibujan sobre la página terminada.
    [Fact]
    public async Task Guardar_DiceLoMismoQueLaPantalla()
    {
        var pdf = await GuardarAsync(Caja(nota: "Di vueltas de más a un cliente"));

        pdf.Texto.ShouldEndWith(PdfLeido.SinEspacios(
            "Miscelánea La Esquina Cierre de caja Sábado 19 de diciembre de 2026 "
            + "Empezó con $ 100.000 Ventas +$ 846.000 Abonos +$ 120.000 Gastos −$ 18.000 Metió +$ 30.000 Sacó −$ 500.000 "
            + "Devoluciones de otros días −$ 35.000 Debía haber $ 543.000 Contó $ 538.000 Faltaron $ 5.000 "
            + "Nota: Di vueltas de más a un cliente ME"));
    }

    [Theory]
    [InlineData("Todo \U0001F389 bien \u2764\uFE0F", "Faltaron$5.000Nota:TodobienME")]
    [InlineData("\U0001F389", "Faltaron$5.000ME")]
    public async Task Guardar_ConEmojisEnLaNota_LosDejaPorFuera(string nota, string final) =>
        (await GuardarAsync(Caja(nota: nota))).Texto.ShouldEndWith(final);

    [Theory]
    [InlineData(543_000, "Cuadró$0")]
    [InlineData(545_000, "Sobraron$2.000")]
    public async Task Guardar_SinNota_TerminaEnElResultado(int contado, string final) =>
        (await GuardarAsync(Caja(contado))).Texto.ShouldEndWith(final + "ME");

    [Fact]
    public async Task Guardar_ConCentavos_VaEnPesosEnteros()
    {
        var caja = Caja(538_000.40m);

        (await GuardarAsync(caja with { Cuenta = caja.Cuenta with { Ventas = Money.De(846_000.40m) } }))
            .Texto.ShouldContain("Ventas+$846.000");
    }

    [Fact]
    public async Task Guardar_SiAlgoCambioDespues_LoDice()
    {
        var caja = Caja(543_000m);

        var pdf = await GuardarAsync(caja with { CuentaCorregida = caja.Cuenta with { Ventas = Money.De(796_000m) } });

        pdf.Texto.ShouldContain("Debíahaber$543.000");
        pdf.Texto.ShouldContain("Conloquecambiódespuésdecerrar,debíahaber$493.000.");
    }

    [Fact]
    public async Task Guardar_ConNotaDe200Caracteres_SigueEnUnaPagina()
    {
        string nota = string.Join(' ', Enumerable.Repeat("vueltas", 25))[..199] + ".";
        _identidad = _identidad with { NombreNegocio = string.Join(' ', Enumerable.Repeat("Miscelánea", 11))[..120] };
        var caja = Caja(1m, nota, Millones);

        var pdf = await GuardarAsync(caja with { CuentaCorregida = caja.Cuenta with { Ventas = Money.De(Millones) } });

        pdf.Paginas.ShouldBe(1);
        pdf.Texto.ShouldContain(PdfLeido.SinEspacios(nota));
        pdf.Texto.ShouldContain("+$12.500.000");
    }

    // MigraDoc no parte una palabra: sin ayuda, el resto quedaría fuera del papel.
    [Fact]
    public async Task Guardar_ConUnaPalabraInterminable_LaParte()
    {
        string nota = new('n', 200);

        var pdf = await GuardarAsync(Caja(nota: nota));

        pdf.Texto.ShouldContain(nota);
        pdf.Trozos.ShouldAllBe(t => t.Length < 40);
    }

    [Fact]
    public async Task Guardar_ConUnNombreAncho_NoSeSaleDelMargen()
    {
        _identidad = _identidad with { NombreNegocio = new('W', 120) };

        var pdf = await GuardarAsync(Caja());

        pdf.Texto.ShouldContain(new string('W', 120));
        BordeDelNombre(pdf).ShouldBeInRange(pdf.Ancho / 2, pdf.Ancho - 14);
    }

    [Fact]
    public async Task Guardar_ConUnNombreCortoDeLetrasAnchas_NoSeSaleDelMargen()
    {
        _identidad = _identidad with { NombreNegocio = new('W', 24) };

        var pdf = await GuardarAsync(Caja());

        pdf.Texto.ShouldContain(new string('W', 24));
        BordeDelNombre(pdf).ShouldBeInRange(pdf.Ancho / 2, pdf.Ancho - 14);
    }

    [Fact]
    public async Task Guardar_ConUnaPalabraLargaQueCabe_NoLaParte()
    {
        string palabra = new('i', 30);
        _identidad = _identidad with { NombreNegocio = palabra };

        (await GuardarAsync(Caja(nota: palabra))).Trozos.Count(t => t == palabra).ShouldBe(2);
    }

    [Fact]
    public async Task Guardar_SinLogo_UsaLasIniciales()
    {
        var pdf = await GuardarAsync(Caja());

        pdf.Trozos.ShouldContain("ME");
        pdf.Imagenes.ShouldBe(0);
        pdf.Dibujo.ShouldContain("0.2 0.4 0.6 rg", customMessage: "El color de la paleta");
    }

    [Fact]
    public async Task Guardar_ConLogo_NoPoneLasIniciales()
    {
        _identidad = _identidad with { RutaDelLogo = CrearLogo(300, 120) };

        var pdf = await GuardarAsync(Caja());

        pdf.Imagenes.ShouldBeGreaterThan(0);
        pdf.Trozos.ShouldNotContain("ME");
    }

    [Fact]
    public async Task Guardar_ConElLogoDanado_UsaLasIniciales()
    {
        string logo = Path.Combine(_carpeta, "logo.png");
        await File.WriteAllTextAsync(logo, "esto no es una imagen", Cancelacion);
        _identidad = _identidad with { RutaDelLogo = logo };

        (await GuardarAsync(Caja())).Trozos.ShouldContain("ME");
    }

    [Fact]
    public async Task Guardar_ConTildesYEnie_NoFalla()
    {
        _identidad = _identidad with { NombreNegocio = "Ñapas & Cía. «Güiro»" };

        var pdf = await GuardarAsync(Caja(nota: "El señor Núñez pagó 2 piñas; ¿faltó algo? 👍"));

        pdf.Texto.ShouldContain("Ñapas&Cía.«Güiro»");
        pdf.Texto.ShouldContain("ElseñorNúñezpagó2piñas;¿faltóalgo?");
    }

    [Fact]
    public async Task Guardar_LlevaSuPropiaTipografia()
    {
        _identidad = _identidad with { RutaDelLogo = CrearLogo(50, 50) };

        var fuentes = (await GuardarAsync(Caja(nota: "No sé"))).Fuentes;

        fuentes.ShouldNotBeEmpty();
        fuentes.ShouldAllBe(f => f.Incrustada && f.Nombre.Contains("IBM Plex Sans", StringComparison.Ordinal));
    }

    // Con una parte cortada, el lector de PDF de Windows deja la hoja en blanco o sin algunos textos.
    [Fact]
    public async Task Guardar_NoDejaPartesCortadas()
    {
        _identidad = _identidad with { RutaDelLogo = CrearLogo(50, 50) };

        (await GuardarAsync(Caja())).PartesCortadas.ShouldBe(0);
    }

    [Fact]
    public async Task Guardar_SobreUnArchivoAbierto_FallaSinDejarNadaAMedias()
    {
        await File.WriteAllTextAsync(Ruta, "el de antes", Cancelacion);
        await using (new FileStream(Ruta, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            // Con un archivo en uso, Windows responde "acceso denegado" o "en uso" según cómo lo tenga el otro programa.
            var error = await Should.ThrowAsync<Exception>(() => GuardarAsync(Caja()));
            (error is IOException or UnauthorizedAccessException).ShouldBeTrue(error.ToString());
        }

        (await File.ReadAllTextAsync(Ruta, Cancelacion)).ShouldBe("el de antes");
        Directory.GetFiles(_carpeta).ShouldBe([Ruta]);
    }

    [Fact]
    public async Task Guardar_SobreOtroPdf_LoReemplaza()
    {
        await GuardarAsync(Caja(nota: "La primera"));

        (await GuardarAsync(Caja(nota: "La segunda"))).Texto.ShouldContain("Lasegunda");
    }

    [Fact]
    public async Task Guardar_EnUnaCarpetaQueNoExiste_Falla() =>
        await Should.ThrowAsync<IOException>(() => Documento().GuardarAsync(
            Caja(), Path.Combine(_carpeta, "no-existe", "Caja.pdf"), Cancelacion));

    [Fact]
    public async Task Guardar_VariosALaVez_CadaUnoSaleComoSolo()
    {
        var solo = (await GuardarAsync(Caja())).Hojas[0].Textos;
        string[] rutas = [.. Enumerable.Range(0, 60).Select(i => Path.Combine(_carpeta, $"{i}.pdf"))];

        await Task.WhenAll(rutas.Select(ruta => Documento().GuardarAsync(Caja(), ruta, Cancelacion)));

        rutas.ShouldAllBe(ruta => PdfLeido.Abrir(ruta).Hojas[0].Textos.SequenceEqual(solo));
    }

    [Fact]
    public async Task Guardar_UnaCajaSinCerrar_EsUnErrorDePrograma() =>
        await Should.ThrowAsync<ArgumentException>(() => GuardarAsync(Caja() with { Cerrada = null, Contado = null }));

    private async Task<PdfLeido> GuardarAsync(DiaDeCaja caja)
    {
        await Documento().GuardarAsync(caja, Ruta, Cancelacion);
        return PdfLeido.Abrir(Ruta);
    }

    // En milímetros, de un nombre de puras W: es la letra más ancha, y a 13 puntos ocupa 12,34.
    private static double BordeDelNombre(PdfLeido pdf)
    {
        double x = 0;
        double derecha = 0;
        foreach (Match paso in Regex.Matches(pdf.Dibujo, @"(?<x>\S+) \S+ Td\s+\((?<letras>W+)\) Tj"))
        {
            x += double.Parse(paso.Groups["x"].Value, CultureInfo.InvariantCulture);
            derecha = Math.Max(derecha, x + (paso.Groups["letras"].Length * 12.34));
        }

        return derecha * 25.4 / 72;
    }

    private DocumentoDeCaja Documento() =>
        new(new ConfiguracionFija(_identidad), new ColorFijo(), NullLogger<DocumentoDeCaja>.Instance);

    private static DiaDeCaja Caja(decimal contado = 538_000m, string? nota = null, decimal? cadaRubro = null)
    {
        Money Valor(decimal valor) => Money.De(cadaRubro is decimal otro ? otro * Math.Sign(valor) : valor);

        return new DiaDeCaja(
            Guid.CreateVersion7(),
            new DateOnly(2026, 12, 19),
            new DateTime(2026, 12, 19, 8, 20, 0),
            new DateTime(2026, 12, 19, 20, 2, 0),
            contado,
            nota,
            new CuentaDeCaja(
                Valor(100_000m), Valor(846_000m), Valor(120_000m), Valor(-18_000m), Valor(30_000m), Valor(-500_000m), Valor(-35_000m)),
            CuentaCorregida: null);
    }

    private string CrearLogo(int ancho, int alto)
    {
        string ruta = Path.Combine(_carpeta, "logo.png");
        byte[] puntos = [.. Enumerable.Range(0, ancho * alto).SelectMany(i => new byte[] { 40, 90, 200, (byte)(i % 256) })];
        var imagen = BitmapSource.Create(ancho, alto, 96, 96, PixelFormats.Bgra32, null, puntos, ancho * 4);
        var codificador = new PngBitmapEncoder { Frames = { BitmapFrame.Create(imagen) } };
        using var archivo = File.Create(ruta);
        codificador.Save(archivo);
        return ruta;
    }

    private sealed class ColorFijo : IColorDeLaPaleta
    {
        public ColorDeMarca De(Paleta paleta) => paleta == Paleta.Vino ? new(51, 102, 153) : default;
    }

    private sealed class ConfiguracionFija(IdentidadDelNegocio identidad) : IServicioDeConfiguracion
    {
        public Task<IdentidadDelNegocio> ObtenerIdentidadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(identidad);

        public Task<Resultado> CambiarPaletaAsync(Paleta paleta, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Resultado> CambiarLogoAsync(string? rutaOrigen, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<DatosNegocio> ObtenerAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado> GuardarAsync(DatosNegocio datos, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
