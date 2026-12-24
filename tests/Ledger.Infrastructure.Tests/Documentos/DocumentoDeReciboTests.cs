using Ledger.Application.Configuracion;
using Ledger.Application.Ventas;
using Ledger.Domain.Configuracion;
using Ledger.Domain.Ventas;

namespace Ledger.Infrastructure.Tests.Documentos;

// Lo que dice el recibo, en los dos formatos, y cómo queda su archivo.
public sealed class DocumentoDeReciboTests : PruebasDeRecibo
{
    [Theory]
    [InlineData(Tirilla, "Recibo 13.pdf")]
    [InlineData(MediaCarta, "Recibo 13 media carta.pdf")]
    public async Task Guardar_DejaElArchivoEnLaCarpetaDeRecibos(FormatoDeRecibo formato, string nombre)
    {
        string ruta = await Documento().GuardarAsync(Contado, formato, Cancelacion);

        ruta.ShouldBe(Path.Combine(Carpeta, "recibos", nombre));
        Directory.GetFiles(Path.Combine(Carpeta, "recibos")).ShouldBe([ruta], "Sin temporales");
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_DiceTodoLoDelRecibo(FormatoDeRecibo formato)
    {
        bool tirilla = formato == Tirilla;

        await DebeDecirAsync(Contado, formato, tirilla
            ? "Recibo de venta N° 13 24 de diciembre de 2026, 10:42 a. m. "
                + "Camiseta básica blanca $ 70.000 2 × $ 35.000 Jean clásico azul $ 89.000 1 × $ 89.000 "
                + "Total $ 159.000 Pagó en efectivo $ 159.000"
            : "Recibo de venta N° 13 24 de diciembre de 2026, 10:42 a. m. Producto Cantidad Precio Subtotal "
                + "Camiseta básica blanca 2 $ 35.000 $ 70.000 Jean clásico azul 1 $ 89.000 $ 89.000 "
                + "Total $ 159.000 Pagó en efectivo $ 159.000");
        await DebeDecirAsync(Credito, formato, (tirilla
            ? "Recibo de venta N° 9 21 de diciembre de 2026, 3:00 p. m. Cliente: Carolina Ríos "
                + "Zapato formal negro $ 230.000 1 × $ 230.000 "
            : "Recibo de venta N° 9 Cliente: Carolina Ríos 21 de diciembre de 2026, 3:00 p. m. "
                + "Producto Cantidad Precio Subtotal Zapato formal negro 1 $ 230.000 $ 230.000 ")
            + "Total $ 230.000 Abonó en efectivo $ 50.000 Queda debiendo $ 180.000 Para pagar el 15 de enero de 2027");
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_UnAbono_DiceLaCompraLoPagadoYLoQueDebe(FormatoDeRecibo formato)
    {
        const string Cuentas = "Compra del 21 de diciembre (venta N° 9) $ 230.000 Había pagado $ 50.000 Abono con Nequi $ 80.000 ";

        var pdf = await GuardarAsync(Abono, formato);

        // En el orden en que se dibuja: en la tirilla, el nombre de la compra sigue en otro renglón, debajo de su cifra.
        pdf.Texto.ShouldContain(PdfLeido.SinEspacios(Cuentas + "Queda debiendo $ 100.000 Para pagar el 15 de enero de 2027"));
        pdf.Hojas[0].EnOrdenDeLectura.ShouldContain(PdfLeido.SinEspacios("Recibo de abono N° 9-1"));
        pdf.Texto.ShouldNotContain("Producto");
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_ElAbonoQueSalda_DiceVentaPagadaSinFechaDePago(FormatoDeRecibo formato)
    {
        string texto = (await GuardarAsync(Abono with { Saldo = 0m }, formato)).Texto;

        texto.ShouldContain("Ventapagada");
        texto.ShouldNotContain("Quedadebiendo");
        texto.ShouldNotContain("Parapagarel");
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_ConLaDeudaSinFechaAcordada_NoDiceCuandoPagar(FormatoDeRecibo formato)
    {
        string texto = (await GuardarAsync(Credito with { FechaAcordada = null }, formato)).Texto;

        texto.ShouldContain("Quedadebiendo$180.000");
        texto.ShouldNotContain("Parapagarel");
    }

    // El programa no sabe a qué hora se pagó lo de otro día.
    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_UnAbonoDeOtroDia_VaSinHora(FormatoDeRecibo formato)
    {
        string texto = (await GuardarAsync(Abono with { Fecha = new DateTime(2026, 12, 23), ConHora = false }, formato)).Texto;

        texto.ShouldContain("23dediciembrede2026");
        texto.ShouldNotContain("a.m.");
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_UnAbonoDeUnaCompraDeOtroAno_DiceElAno(FormatoDeRecibo formato) =>
        (await GuardarAsync(Abono with { Fecha = new DateTime(2027, 1, 10, 9, 0, 0) }, formato))
            .Texto.ShouldContain("Compradel21dediciembrede2026(ventaN°9)");

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_SiempreDiceQueNoEsFactura(FormatoDeRecibo formato)
    {
        foreach (var recibo in new[] { Contado, Credito, Abono, Anulado })
        {
            string texto = (await GuardarAsync(recibo, formato)).Texto;

            texto.ShouldContain(PdfLeido.SinEspacios(NoEsFactura));
            texto.Replace(PdfLeido.SinEspacios(NoEsFactura), string.Empty, StringComparison.Ordinal)
                .ShouldNotContain("factura", Case.Insensitive);
        }
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_NoDiceLaComisionNiElCanal(FormatoDeRecibo formato)
    {
        var fecha = new DateTime(2026, 12, 21, 15, 0, 0);
        var venta = new VentaDetalle(
            Guid.CreateVersion7(), 9, fecha, "Carolina Ríos", "310 555 1234", "Instagram", Guid.CreateVersion7(), CondicionDePago.Credito,
            230_000m, 10m, 23_000m, 230_000m, false, null, null,
            [new LineaVendida(Guid.CreateVersion7(), "Zapato formal negro", 1, 230_000m, null)], [], null);

        string texto = (await GuardarAsync(Recibo.DeLaVenta(venta), formato)).Texto;

        texto.ShouldContain("Zapatoformalnegro");
        foreach (string interno in new[] { "Comisi", "$23.000", "$207.000", "Instagram", "Canal", "Costo" })
        {
            texto.ShouldNotContain(interno, Case.Insensitive);
        }
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_SinDatosDelNegocio_NoDejaHuecos(FormatoDeRecibo formato)
    {
        Negocio = Negocio with { Recibo = new DatosDelRecibo(null, null, null, null, formato) };

        var hoja = (await GuardarAsync(Contado, formato)).Hojas[0];

        hoja.EnOrdenDeLectura.ShouldNotContain("Tel.");
        hoja.EnOrdenDeLectura.ShouldNotContain("Cliente");
        hoja.EnOrdenDeLectura.ShouldEndWith("$159.000" + PdfLeido.SinEspacios(NoEsFactura));
        double nombre = hoja.Textos.First(t => t.Texto == "Urbana").Y;
        double titulo = hoja.Textos.First(t => t.Texto == "Recibo").Y;
        (nombre - titulo).ShouldBeLessThan(60);
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_ConDatosSinRotulo_LesPoneElSuyo(FormatoDeRecibo formato)
    {
        Negocio = Negocio with { Recibo = Negocio.Recibo with { Documento = "900.000.000-0", Telefono = "WhatsApp 300 000 0000" } };

        string texto = (await GuardarAsync(Contado, formato)).Texto;

        texto.ShouldContain("NITocédula900.000.000-0");
        texto.ShouldContain("WhatsApp3000000000");
        texto.ShouldNotContain("Tel.");
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_Anulado_DiceFechaYMotivo(FormatoDeRecibo formato)
    {
        var pdf = await GuardarAsync(Anulado, formato);

        pdf.Texto.ShouldContain(PdfLeido.SinEspacios("ANULADO El 23 de diciembre de 2026. Motivo: devolvió el producto."));
        (await GuardarAsync(Contado, formato)).Texto.ShouldNotContain("ANULADO");

        // El recuadro empieza en el margen, igual que el título, y el texto queda adentro.
        var textos = pdf.Hojas[0].Textos;
        textos.First(t => t.Texto == "ANULADO").X.ShouldBe(textos.First(t => t.Texto == "Recibo").X + 10.5, tolerance: 0.5);
    }

    // El gris de lo secundario es más oscuro que el de las cuentas anuladas: si fueran iguales no se distinguirían.
    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_Anulado_TieneDosGrises(FormatoDeRecibo formato)
    {
        const string Secundario = "0.267 0.267 0.267 rg";
        const string CuentaAnulada = "0.412 0.412 0.412 rg";

        string anulado = (await GuardarAsync(Anulado, formato)).Dibujo;
        string contado = (await GuardarAsync(Contado, formato)).Dibujo;

        anulado.ShouldContain(Secundario);
        anulado.ShouldContain(CuentaAnulada);
        contado.ShouldContain(Secundario);
        contado.ShouldNotContain(CuentaAnulada);
    }

    // Más oscura que las cuentas parecería lo único que todavía vale.
    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_LaNotaDeUnaCuenta_EnUnAnuladoVaDelGrisDeLasCuentas(FormatoDeRecibo formato)
    {
        var recibo = Credito with { PagoAnulado = new DateTime(2026, 12, 23, 9, 0, 0) };

        var anulado = (await GuardarAsync(recibo with { Anulacion = Anulado.Anulacion }, formato)).Hojas[0].Textos;
        var vigente = (await GuardarAsync(recibo, formato)).Hojas[0].Textos;

        foreach (string palabra in new[] { "Ese", "Para" })
        {
            anulado.Single(t => t.Texto == palabra).Color.ShouldBe("0.412 0.412 0.412");
            vigente.Single(t => t.Texto == palabra).Color.ShouldBe("0.267 0.267 0.267");
        }
    }

    [Fact]
    public async Task Tirilla_LaCantidadDeUnProducto_EnUnAnuladoVaDelGrisDeLasCuentas()
    {
        (await GuardarAsync(Anulado, Tirilla)).Hojas[0].Textos.Single(t => t.Texto.EndsWith('×')).Color.ShouldBe("0.412 0.412 0.412");
        (await GuardarAsync(Credito, Tirilla)).Hojas[0].Textos.Single(t => t.Texto.EndsWith('×')).Color.ShouldBe("0.267 0.267 0.267");
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_ConElAbonoInicialAnulado_LoDiceJuntoAlAbono(FormatoDeRecibo formato)
    {
        var recibo = Credito with { PagoAnulado = new DateTime(2026, 12, 23, 9, 0, 0) };
        const string Aviso = "Abonóenefectivo$50.000Eseabonoseanulóel23dediciembrede2026.Quedadebiendo";

        (await GuardarAsync(recibo, formato)).Texto.ShouldContain(Aviso);

        string deLaAnulada = (await GuardarAsync(recibo with { Anulacion = Anulado.Anulacion }, formato)).Texto;
        deLaAnulada.ShouldContain(Aviso);
        deLaAnulada.ShouldContain("ANULADO");
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_DosVeces_ReemplazaElArchivo(FormatoDeRecibo formato)
    {
        string ruta = await Documento().GuardarAsync(Credito with { Cliente = "Primera" }, formato, Cancelacion);

        (await Documento().GuardarAsync(Credito with { Cliente = "Segunda" }, formato, Cancelacion)).ShouldBe(ruta);

        PdfLeido.Abrir(ruta).Texto.ShouldContain("Segunda");
        Directory.GetFiles(Path.GetDirectoryName(ruta)!).ShouldBe([ruta]);
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_ElMismoMuchasVecesALaVez_NingunaFalla(FormatoDeRecibo formato)
    {
        string[] rutas = await Task.WhenAll(Enumerable.Range(0, 24).Select(_ => Documento().GuardarAsync(Contado, formato, Cancelacion)));

        string ruta = rutas.Distinct().ShouldHaveSingleItem();
        PdfLeido.Abrir(ruta).Texto.ShouldContain("Camisetabásicablanca");
        Directory.GetFiles(Path.GetDirectoryName(ruta)!).ShouldBe([ruta]);
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_ConElArchivoAbierto_FallaYLoDejaIgual(FormatoDeRecibo formato)
    {
        string ruta = await Documento().GuardarAsync(Credito, formato, Cancelacion);
        byte[] antes = await File.ReadAllBytesAsync(ruta, Cancelacion);
        await using (new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            // Con un archivo en uso, Windows responde "acceso denegado" o "en uso" según cómo lo tenga el otro programa.
            var error = await Should.ThrowAsync<Exception>(
                () => Documento().GuardarAsync(Credito with { Cliente = "Otra" }, formato, Cancelacion));
            (error is IOException or UnauthorizedAccessException).ShouldBeTrue(error.ToString());
        }

        (await File.ReadAllBytesAsync(ruta, Cancelacion)).ShouldBe(antes);
        Directory.GetFiles(Path.GetDirectoryName(ruta)!).ShouldBe([ruta]);
    }

    [Theory]
    [InlineData(Tirilla)]
    [InlineData(MediaCarta)]
    public async Task Guardar_ConLogo_NoPoneLasIniciales(FormatoDeRecibo formato)
    {
        (await GuardarAsync(Contado, formato)).Trozos.ShouldContain("MU");
        Logo = CrearLogo();

        var pdf = await GuardarAsync(Contado, formato);

        pdf.Imagenes.ShouldBeGreaterThan(0);
        pdf.Trozos.ShouldNotContain("MU");
    }

    private async Task DebeDecirAsync(Recibo recibo, FormatoDeRecibo formato, string esperado)
    {
        string texto = (await GuardarAsync(recibo, formato)).Hojas[0].EnOrdenDeLectura;

        foreach (string dato in new[] { "ModaUrbana", "NIT900.000.000-0", "Calle10#5-20", "Tel.3000000000" })
        {
            texto.ShouldContain(dato);
        }

        texto.ShouldEndWith(PdfLeido.SinEspacios($"{esperado} Gracias por su compra {NoEsFactura}"));
    }
}
