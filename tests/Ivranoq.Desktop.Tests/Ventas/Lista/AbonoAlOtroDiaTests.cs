using System.Globalization;
using Ivranoq.Application.Productos;
using Ivranoq.Desktop.Ventas.Lista;
using static Ivranoq.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ivranoq.Desktop.Tests.Ventas.Lista;

public sealed class AbonoAlOtroDiaTests
{
    private readonly RelojFijo _reloj = new(new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5)));
    private readonly AbonoViewModel _abono;

    public AbonoAlOtroDiaTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _abono = new AbonoViewModel(_reloj);
        _abono.MetodosPago.Add(new OpcionDeLista(Efectivo, "Efectivo"));
        _abono.Vaciar();
    }

    [Theory]
    [InlineData("volver a la ventana")]
    [InlineData("escribir el monto")]
    [InlineData("saldar")]
    public void EnBlanco_TomaLaFechaNueva(string como)
    {
        _reloj.Ahora = _reloj.Ahora.AddDays(1);

        switch (como)
        {
            case "volver a la ventana":
                _abono.ProponerLaFechaDeHoy();
                break;
            case "escribir el monto":
                _abono.Monto = "2";
                break;
            default:
                _abono.ArmarPago().Valor.Fecha.ShouldBe(new DateOnly(2026, 12, 16));
                break;
        }

        _abono.Fecha.ShouldBe(new DateTime(2026, 12, 16));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ConLaFechaElegidaOElMontoEscrito_NoSeToca(bool tocarLaFecha)
    {
        if (tocarLaFecha)
        {
            _abono.Fecha = new DateTime(2026, 12, 14);
            _abono.Fecha = new DateTime(2026, 12, 15);
        }
        else
        {
            _abono.Monto = "20.000";
        }

        _reloj.Ahora = _reloj.Ahora.AddDays(1);
        _abono.ProponerLaFechaDeHoy();
        _abono.Monto = "30.000";

        _abono.Fecha.ShouldBe(new DateTime(2026, 12, 15));
    }

    [Fact]
    public void FechaQueNoSeEntendio_SeSigueAvisando()
    {
        _abono.AvisarFechaNoEntendida();
        _reloj.Ahora = _reloj.Ahora.AddDays(1);

        _abono.ProponerLaFechaDeHoy();

        _abono.ArmarPago().Error.ShouldBe(AbonoViewModel.FechaNoEntendida);
    }
}
