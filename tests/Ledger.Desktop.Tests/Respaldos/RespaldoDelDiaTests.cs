using System.IO;
using Ledger.Desktop.Respaldos;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Tests.Respaldos;

public sealed class RespaldoDelDiaTests
{
    private readonly RespaldosFalsos _servicio = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly RegistroFalso<RespaldoDelDia> _registro = new();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SiSaleBienOYaEstaba_NoInterrumpe(bool creado)
    {
        _servicio.Automatico = () => Resultado.Exito(creado);

        await HacerAsync();

        _servicio.AutomaticosPedidos.ShouldBe(1);
        _dialogos.UltimoAviso.ShouldBeNull();
    }

    [Fact]
    public async Task SiNoSePudoHacer_LoDiceYDondeSeGuardan()
    {
        _servicio.Automatico = () => throw new IOException("Espacio en disco insuficiente.");

        await HacerAsync();

        _dialogos.UltimoAviso.ShouldBe(
            "No se pudo hacer el respaldo de hoy. Revise que el computador tenga espacio.\n\n" +
            $"Los respaldos se guardan en:\n{_servicio.CarpetaPropia}");
        _registro.Errores.Single().ShouldBeOfType<IOException>();
    }

    [Fact]
    public async Task SiLaBaseEstaDanada_PideAyudaTecnica()
    {
        _servicio.Automatico = () => Resultado.Fallo<bool>("Está dañado.");

        await HacerAsync();

        _dialogos.UltimoAviso!.ShouldContain("encontró daños");
        _registro.Errores.Count.ShouldBe(1);
    }

    private Task HacerAsync() => new RespaldoDelDia(_servicio, _dialogos, _registro).HacerAsync();
}
