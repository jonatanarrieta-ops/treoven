using Ivranoq.Domain.Configuracion;

namespace Ivranoq.Domain.Tests.Configuracion;

public sealed class ElementoDeCatalogoTests
{
    [Fact]
    public void Crear_QuedaActivoYConElNombreSinEspaciosSobrantes()
    {
        var categoria = new Categoria("  Libretas ", 1);

        categoria.Nombre.ShouldBe("Libretas");
        categoria.Orden.ShouldBe(1);
        categoria.Activo.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConNombreVacio_Lanza(string nombre)
    {
        Should.Throw<ArgumentException>(() => new MetodoPago(nombre, 1, esEfectivo: false));
    }

    [Fact]
    public void Crear_ConNombreDemasiadoLargo_Lanza()
    {
        string nombre = new('a', ElementoDeCatalogo.LongitudMaximaNombre + 1);

        Should.Throw<ArgumentException>(() => new Categoria(nombre, 1));
    }

    [Fact]
    public void Crear_ConNombreDelLargoMaximo_SeAcepta()
    {
        string nombre = new('a', ElementoDeCatalogo.LongitudMaximaNombre);

        new Categoria(nombre, 1).Nombre.ShouldBe(nombre);
    }

    [Fact]
    public void Renombrar_ValidaYNormalizaIgualQueAlCrear()
    {
        var categoria = new Categoria("Termos", 1);

        categoria.Renombrar(" Termos de acero ");

        categoria.Nombre.ShouldBe("Termos de acero");
        Should.Throw<ArgumentException>(() => categoria.Renombrar(" "));
        categoria.Nombre.ShouldBe("Termos de acero");
    }

    [Fact]
    public void DesactivarYActivar_CambianElEstado()
    {
        var metodo = new MetodoPago("Transferencia", 2, esEfectivo: false);

        metodo.Desactivar();
        metodo.Activo.ShouldBeFalse();

        metodo.Activar();
        metodo.Activo.ShouldBeTrue();
    }

    [Fact]
    public void CanalVenta_GuardaSiEsVirtual()
    {
        var canal = new CanalVenta("WhatsApp", 2, esVirtual: true);

        canal.EsVirtual.ShouldBeTrue();

        canal.MarcarComoVirtual(false);
        canal.EsVirtual.ShouldBeFalse();
    }

    [Fact]
    public void MetodoPago_GuardaSiEsEfectivo()
    {
        var metodo = new MetodoPago("Efectivo", 1, esEfectivo: true);

        metodo.EsEfectivo.ShouldBeTrue();

        metodo.MarcarComoEfectivo(false);
        metodo.EsEfectivo.ShouldBeFalse();
    }
}
