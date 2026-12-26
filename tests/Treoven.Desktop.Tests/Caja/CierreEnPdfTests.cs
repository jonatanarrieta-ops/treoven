using System.ComponentModel;
using System.IO;
using Treoven.Desktop.Common;
using Wpf.Ui.Controls;
using static Treoven.Desktop.Tests.Caja.CajaDePrueba;

namespace Treoven.Desktop.Tests.Caja;

public sealed class CierreEnPdfTests
{
    private const string Ruta = @"D:\Cierres\Caja 2026-12-22.pdf";

    [Fact]
    public async Task Pdf_NombreSugerido()
    {
        var dias = await DiasDePrueba.CargarAsync();
        dias.Elegir(19);

        await dias.ViewModel.GuardarEnPdfCommand.ExecuteAsync(null);

        dias.Dialogos.NombresSugeridos.ShouldBe(["Caja 2026-12-19.pdf"]);
    }

    [Fact]
    public async Task Pdf_SeGuardaYSeAbre()
    {
        var caja = await CerradaAsync();

        await caja.ViewModel.GuardarEnPdfCommand.ExecuteAsync(null);

        caja.Pdf.Guardados.ShouldBe([(caja.Servicio.Estado.DeHoy!, Ruta)]);
        caja.Pdf.Sistema.Abiertos.ShouldBe([Ruta]);
        caja.ViewModel.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task Pdf_DeUnDiaAnterior_EsElDelElegido()
    {
        var dias = await DiasDePrueba.CargarAsync();
        dias.Dialogos.Archivo = Ruta;
        dias.Elegir(18);

        await dias.ViewModel.GuardarEnPdfCommand.ExecuteAsync(null);

        dias.Pdf.Guardados.ShouldHaveSingleItem().Caja.Dia.Day.ShouldBe(18);
        dias.Pdf.Sistema.Abiertos.ShouldBe([Ruta]);
    }

    [Fact]
    public async Task Pdf_SiSeCancela_NoHaceNada()
    {
        var caja = await CerradaAsync();
        caja.Dialogos.Archivo = null;

        await caja.ViewModel.GuardarEnPdfCommand.ExecuteAsync(null);

        caja.Dialogos.NombresSugeridos.Count.ShouldBe(1);
        caja.Pdf.Guardados.ShouldBeEmpty();
        caja.Pdf.Sistema.Abiertos.ShouldBeEmpty();
        caja.ViewModel.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    public async Task Pdf_SiNoSePuedeEscribir_LoDice(Type error)
    {
        var caja = await CerradaAsync();
        caja.Pdf.Error = (Exception)Activator.CreateInstance(error)!;

        await caja.ViewModel.GuardarEnPdfCommand.ExecuteAsync(null);

        caja.Pdf.Sistema.Abiertos.ShouldBeEmpty();
        Decir(caja.ViewModel.Aviso).ShouldBe((InfoBarSeverity.Error,
            "No se pudo guardar “Caja 2026-12-22.pdf”. Si lo tiene abierto en otro programa, ciérrelo. Si no, elija otra carpeta."));
        caja.Pdf.Registro.Errores.ShouldBe([caja.Pdf.Error]);
        caja.Pdf.Registro.Mensajes.ShouldBe(["No se pudo guardar el PDF del cierre de caja"]);
    }

    [Fact]
    public async Task Pdf_DeUnDiaAnterior_TambienDiceQueNoSePudo_YAlRepetirSeQuita()
    {
        var dias = await DiasDePrueba.CargarAsync();
        dias.Dialogos.Archivo = Ruta;
        dias.Pdf.Error = new IOException();
        await dias.ViewModel.GuardarEnPdfCommand.ExecuteAsync(null);
        dias.ViewModel.Aviso.EstaVisible.ShouldBeTrue();

        dias.Pdf.Error = null;
        await dias.ViewModel.GuardarEnPdfCommand.ExecuteAsync(null);

        dias.ViewModel.Aviso.EstaVisible.ShouldBeFalse();
        dias.Pdf.Guardados.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Pdf_SiNoSePuedeAbrir_DiceDondeQuedo()
    {
        var caja = await CerradaAsync();
        caja.Pdf.Sistema.ErrorAlAbrir = new Win32Exception();

        await caja.ViewModel.GuardarEnPdfCommand.ExecuteAsync(null);

        Decir(caja.ViewModel.Aviso).ShouldBe((InfoBarSeverity.Warning, $"El PDF quedó guardado en {Ruta}, pero no se pudo abrir."));
    }

    [Fact]
    public async Task Pdf_DobleClic_UnSoloArchivo()
    {
        var caja = await CerradaAsync();
        var dias = await DiasDePrueba.CargarAsync();
        dias.Dialogos.Archivo = Ruta;
        var escribiendo = new TaskCompletionSource();
        caja.Pdf.Demora = dias.Pdf.Demora = escribiendo.Task;

        var clics = Task.WhenAll(
            caja.ViewModel.GuardarEnPdfCommand.ExecuteAsync(null),
            caja.ViewModel.GuardarEnPdfCommand.ExecuteAsync(null),
            dias.ViewModel.GuardarEnPdfCommand.ExecuteAsync(null),
            dias.ViewModel.GuardarEnPdfCommand.ExecuteAsync(null));
        escribiendo.SetResult();
        await clics;

        (caja.Pdf.Guardados.Count, caja.Dialogos.NombresSugeridos.Count).ShouldBe((1, 1));
        (dias.Pdf.Guardados.Count, dias.Dialogos.NombresSugeridos.Count).ShouldBe((1, 1));
    }

    private static (InfoBarSeverity Severidad, string Mensaje) Decir(Aviso aviso)
    {
        aviso.EstaVisible.ShouldBeTrue();
        return (aviso.Severidad, aviso.Mensaje);
    }

    private static async Task<CajaDePrueba> CerradaAsync()
    {
        var caja = new CajaDePrueba(CerradaHoy()) { Dialogos = { Archivo = Ruta } };
        await caja.ViewModel.CargarAsync();
        return caja;
    }
}
