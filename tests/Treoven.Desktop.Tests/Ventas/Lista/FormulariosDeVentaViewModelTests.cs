using System.Globalization;
using Treoven.Application.Productos;
using Treoven.Application.Ventas;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Ventas.Lista;
using Treoven.Domain.Ventas;
using static Treoven.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Treoven.Desktop.Tests.Ventas.Lista;

public sealed class FormulariosDeVentaViewModelTests
{
    private static readonly VentaDetalle DeLaura = new(
        VentaDos, 2, new DateTime(2026, 12, 14, 9, 0, 0), "Laura", null, "Tienda física", Tienda, CondicionDePago.Credito,
        96_000m, 10m, 9_600m, 70_000m, false, null, null, [], [], FechaAcordada);

    private readonly FormulariosDeVentaViewModel _formularios =
        new(new RecibosFalsos().ViewModel(), new RelojFijo(new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5))));

    public FormulariosDeVentaViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _formularios.MostrarOpciones(new OpcionesDeVenta(
            [new CanalResumen(Tienda, "Tienda física", false)],
            [new OpcionDeLista(Efectivo, "Efectivo"), new OpcionDeLista(Transferencia, "Transferencia")],
            [new ClienteResumen(Guid.CreateVersion7(), "Laura", null)]));
        _formularios.Cerrar(DeLaura);
    }

    [Fact]
    public void Alternar_ElQueYaEstaAbierto_LoCierraYLoVacia()
    {
        _formularios.Alternar(FormularioDeVenta.Abono, DeLaura);
        _formularios.Abierto.ShouldBe(FormularioDeVenta.Abono);
        _formularios.Abono.Monto = "20.000";
        _formularios.Abono.Metodo = _formularios.Abono.MetodosPago[1];

        _formularios.Alternar(FormularioDeVenta.Abono, DeLaura);

        _formularios.Abierto.ShouldBe(FormularioDeVenta.Ninguno);
        _formularios.Abono.Monto.ShouldBeEmpty();
        _formularios.Abono.Metodo!.Nombre.ShouldBe("Efectivo");
    }

    [Theory]
    [InlineData(FormularioDeVenta.Abono, FormularioDeVenta.Correccion)]
    [InlineData(FormularioDeVenta.Correccion, FormularioDeVenta.Anulacion)]
    [InlineData(FormularioDeVenta.Anulacion, FormularioDeVenta.Abono)]
    public void Alternar_Otro_DescartaLoEscrito(FormularioDeVenta primero, FormularioDeVenta otro)
    {
        _formularios.Alternar(primero, DeLaura);
        _formularios.Abono.Monto = "20.000";
        _formularios.Correccion.Cliente = "Pedro";
        _formularios.MotivoAnulacion = "Se registró dos veces";

        _formularios.Alternar(otro, DeLaura);

        _formularios.Abierto.ShouldBe(otro);
        _formularios.Abono.Monto.ShouldBeEmpty();
        _formularios.Correccion.Cliente.ShouldBe("Laura");
        _formularios.MotivoAnulacion.ShouldBeEmpty();
    }

    [Fact]
    public void QuedaPorGuardar_SoloConLaCorreccionAbiertaYCambiada()
    {
        _formularios.Correccion.Cliente = "Pedro";
        _formularios.QuedaPorGuardar.ShouldBeFalse();

        _formularios.Alternar(FormularioDeVenta.Correccion, DeLaura);
        _formularios.QuedaPorGuardar.ShouldBeFalse();

        _formularios.Correccion.Cliente = "Pedro";
        _formularios.QuedaPorGuardar.ShouldBeTrue();

        _formularios.Alternar(FormularioDeVenta.Abono, DeLaura);
        _formularios.Correccion.Cliente = "Pedro";
        _formularios.QuedaPorGuardar.ShouldBeFalse();
    }
}
