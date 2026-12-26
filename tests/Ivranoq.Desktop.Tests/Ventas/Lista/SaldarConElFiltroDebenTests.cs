using System.Globalization;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Desktop.Ventas;
using Ivranoq.Desktop.Ventas.Lista;
using Ivranoq.Domain.Common;
using static Ivranoq.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ivranoq.Desktop.Tests.Ventas.Lista;

public sealed class SaldarConElFiltroDebenTests
{
    private readonly ConsultaFalsa _consulta = new();
    private readonly CobrosFalsos _cobros = new();
    private readonly VentasViewModel _vm;

    public SaldarConElFiltroDebenTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var reloj = new RelojFijo(new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5)));
        var detalle = new DetalleVentaViewModel(
            _consulta, new VentasFalsas(), _cobros, new ImagenesFalsas(), new DialogosFalsos(), new RecibosFalsos().ViewModel(), reloj);
        _vm = new VentasViewModel(_consulta, detalle, new VentaPorAbrir(), new ImagenesFalsas(), reloj);
        TablaSimulada.Conectar(_vm, nameof(_vm.Ventas), () => _vm.VentaSeleccionada = null);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("70.000")]
    public async Task SaldarConElFiltroDeben_SiFallaLaRelectura_DiceDondeEstaElRecibo(string? abono)
    {
        await VerLasQueDebenAsync();
        _consulta.LecturasQueFallan = 1;
        _consulta.SinResultados = true;

        await Should.ThrowAsync<InvalidOperationException>(() => PagarAsync(abono));

        _vm.Detalle.Aviso.EstaVisible.ShouldBeTrue();
        _vm.Detalle.Aviso.Mensaje.ShouldEndWith(" El recibo está en Todas.");
        _vm.VentaSeleccionada.ShouldBeNull();
        _vm.Detalle.HayVenta.ShouldBeFalse();
    }

    [Fact]
    public async Task AbonarUnaParteConElFiltroDeben_SiFallaLaRelectura_NoHablaDeTodas()
    {
        await VerLasQueDebenAsync();
        _consulta.LecturasQueFallan = 1;

        await Should.ThrowAsync<InvalidOperationException>(() => PagarAsync("20.000"));

        _vm.Detalle.Aviso.Mensaje.ShouldBe("Abono registrado.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SaldarConElFiltroDeben_SiYaSeEligioOtra_DiceDeCualVentaYDondeEstaElRecibo(bool yaGuardada)
    {
        await VerLasQueDebenAsync();
        _cobros.Pendiente = new TaskCompletionSource<Resultado>();
        _consulta.RetenerDetalles = true;
        var saldar = PagarAsync(abono: null);
        if (yaGuardada)
        {
            _cobros.Pendiente.SetResult(Resultado.Exito());
        }

        _vm.VentaSeleccionada = _vm.Ventas[1];
        _cobros.Pendiente.TrySetResult(Resultado.Exito());
        _consulta.ResponderDetalle(0);
        if (yaGuardada)
        {
            _consulta.ResponderDetalle(1);
        }

        await saldar;

        _vm.Detalle.Venta!.Id.ShouldBe(VentaUno);
        _vm.Detalle.Aviso.EstaVisible.ShouldBeTrue();
        _vm.Detalle.Aviso.Mensaje.ShouldBe("Venta N° 2: Venta saldada: ya no debe nada. El recibo está en Todas.");
    }

    private async Task VerLasQueDebenAsync()
    {
        await _vm.CargarAsync();
        _vm.EstadoSeleccionado = _vm.Estados[1];
        _vm.VentaSeleccionada = _vm.Ventas[0];
    }

    private Task PagarAsync(string? abono)
    {
        _vm.Detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        _vm.Detalle.Formularios.Abono.Monto = abono ?? string.Empty;
        return (abono is null ? _vm.Detalle.SaldarCommand : _vm.Detalle.RegistrarAbonoCommand).ExecuteAsync(null);
    }
}
