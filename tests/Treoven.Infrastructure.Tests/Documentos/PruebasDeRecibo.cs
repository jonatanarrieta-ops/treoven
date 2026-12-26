using System.Windows.Media;
using System.Windows.Media.Imaging;
using Treoven.Application.Configuracion;
using Treoven.Application.Ventas;
using Treoven.Domain.Common;
using Treoven.Domain.Configuracion;
using Treoven.Infrastructure.Almacenamiento;
using Treoven.Infrastructure.Documentos;
using Microsoft.Extensions.Logging.Abstractions;

namespace Treoven.Infrastructure.Tests.Documentos;

public abstract class PruebasDeRecibo : IDisposable
{
    protected const FormatoDeRecibo Tirilla = FormatoDeRecibo.Tirilla;
    protected const FormatoDeRecibo MediaCarta = FormatoDeRecibo.MediaCarta;
    protected const string NoEsFactura =
        "Recibo interno. No es factura electrónica de venta ni documento equivalente (tiquete POS).";

    protected static readonly Recibo Contado = new(
        "13", new DateTime(2026, 12, 24, 10, 42, 0), ConHora: true, Cliente: null,
        [new("Camiseta básica blanca", 2, 35_000m, 70_000m), new("Jean clásico azul", 1, 89_000m, 89_000m)],
        Abono: null, 159_000m, 159_000m, "Efectivo", Saldo: 0m, FechaAcordada: null, FechaDeAnulacionDelPago: null, Anulacion: null);

    protected static readonly Recibo Credito = new(
        "9", new DateTime(2026, 12, 21, 15, 0, 0), ConHora: true, "Carolina Ríos",
        [new("Zapato formal negro", 1, 230_000m, 230_000m)],
        Abono: null, 230_000m, 50_000m, "Efectivo", 180_000m, new DateOnly(2027, 1, 15), FechaDeAnulacionDelPago: null, Anulacion: null);

    protected static readonly Recibo Abono = new(
        "9-1", new DateTime(2026, 12, 24, 11, 15, 0), ConHora: true, "Carolina Ríos", Lineas: [],
        new AbonoDelRecibo(new DateTime(2026, 12, 21, 15, 0, 0), 9, 50_000m),
        230_000m, 80_000m, "Nequi", 100_000m, new DateOnly(2027, 1, 15), FechaDeAnulacionDelPago: null, Anulacion: null);

    protected static readonly Recibo Anulado = new(
        "11", new DateTime(2026, 12, 22, 16, 20, 0), ConHora: true, "Marta Ruiz",
        [new("Gorra trucker", 1, 45_000m, 45_000m)],
        Abono: null, 45_000m, 45_000m, "Nequi", Saldo: 0m, FechaAcordada: null, FechaDeAnulacionDelPago: null,
        new AnulacionDeRecibo(new DateTime(2026, 12, 23, 9, 0, 0), "devolvió el producto"));

    protected string Carpeta { get; } = Directory.CreateTempSubdirectory("ivranoq-recibo-").FullName;

    protected DatosNegocio Negocio { get; set; } = new("Moda Urbana", new DatosDelRecibo(
        "NIT 900.000.000-0", "300 000 0000", "Calle 10 # 5-20", "Gracias por su compra", Tirilla));

    protected string? Logo { get; set; }

    protected static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        Directory.Delete(Carpeta, recursive: true);
        GC.SuppressFinalize(this);
    }

    private protected async Task<PdfLeido> GuardarAsync(Recibo recibo, FormatoDeRecibo formato) =>
        PdfLeido.Abrir(await Documento().GuardarAsync(recibo, formato, Cancelacion));

    protected DocumentoDeRecibo Documento()
    {
        var negocio = ConfiguracionNegocio.Crear(Negocio.NombreNegocio).Valor;
        negocio.ActualizarDatos(Negocio.NombreNegocio, Negocio.Recibo).EsExitoso.ShouldBeTrue();
        negocio.CambiarLogo(Logo);
        var guardado = new NegocioGuardado(negocio);
        return new(
            new ServicioDeConfiguracion(guardado, guardado), guardado, new RutasDeDatos(Carpeta), NullLogger<DocumentoDeRecibo>.Instance);
    }

    protected string CrearLogo(int ancho = 2, int alto = 1)
    {
        string ruta = Path.Combine(Carpeta, "logo.png");
        var imagen = BitmapSource.Create(
            ancho, alto, 96, 96, PixelFormats.Bgr24, null, new byte[ancho * alto * 3], ancho * 3);
        using var archivo = File.Create(ruta);
        new PngBitmapEncoder { Frames = { BitmapFrame.Create(imagen) } }.Save(archivo);
        return ruta;
    }

    private sealed class NegocioGuardado(ConfiguracionNegocio negocio) : IConfiguracionNegocioRepository, IAlmacenDeLogo, IColorDeLaPaleta
    {
        public Task<ConfiguracionNegocio?> ObtenerAsync(CancellationToken cancellationToken) =>
            Task.FromResult<ConfiguracionNegocio?>(negocio);

        public string Ruta(string nombre) => nombre;

        public ColorDeMarca De(Paleta paleta) => new(14, 116, 144);

        public Task ActualizarAsync(ConfiguracionNegocio configuracion, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public void Eliminar(string nombre) => throw new NotSupportedException();
    }
}
