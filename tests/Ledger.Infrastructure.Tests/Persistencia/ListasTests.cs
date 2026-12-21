using Ledger.Application.Configuracion;
using Ledger.Domain.Common;
using Ledger.Domain.Productos;
using Ledger.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Tests.Persistencia;

public sealed class ListasTests : IAsyncLifetime
{
    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private ServicioDeListas _listas = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        _listas = new ServicioDeListas(new ListasRepository(_baseDeDatos.ComoFabrica()));
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task Catalogos_iniciales_son_neutros()
    {
        await using var contexto = _baseDeDatos.NuevoContexto();
        var metodos = await contexto.MetodosPago.OrderBy(m => m.Orden).Select(m => m.Nombre).ToListAsync(Cancelacion);
        var canales = await contexto.CanalesVenta.OrderBy(c => c.Orden).ToListAsync(Cancelacion);

        metodos.ShouldBe(["Efectivo", "Nequi", "Daviplata", "Transferencia", "Tarjeta"]);
        canales.Select(c => c.Nombre).ShouldBe(["Tienda", "WhatsApp", "Redes sociales"]);
        canales.Select(c => c.EsVirtual).ShouldBe([false, true, true]);
        (await contexto.Categorias.CountAsync(Cancelacion)).ShouldBe(0);
    }

    [Fact]
    public async Task Crear_QuedaAlFinalYNoSeRepiteAunqueCambienTildesOMayusculas()
    {
        (await _listas.CrearAsync(TipoDeLista.MetodosDePago, " Crédito ", false, Cancelacion)).EsExitoso.ShouldBeTrue();

        (await _listas.CrearAsync(TipoDeLista.MetodosDePago, "CREDITO", false, Cancelacion)).Error.ShouldBe("Ya existe \"Crédito\".");
        var metodos = await _listas.ListarAsync(TipoDeLista.MetodosDePago, Cancelacion);
        metodos.Select(m => m.Nombre).ShouldBe(["Efectivo", "Nequi", "Daviplata", "Transferencia", "Tarjeta", "Crédito"]);
    }

    [Fact]
    public async Task Crear_RepetidoDesactivado_PideActivarlo()
    {
        var redes = await BuscarAsync(TipoDeLista.CanalesDeVenta, "Redes sociales");
        await _listas.CambiarActivoAsync(TipoDeLista.CanalesDeVenta, redes.Id, false, Cancelacion);

        (await _listas.CrearAsync(TipoDeLista.CanalesDeVenta, "redes sociales", true, Cancelacion)).Error!.ShouldContain("está desactivado");
    }

    [Fact]
    public async Task Canal_SeCreaYSeCambiaEntreFisicoYVirtual()
    {
        await _listas.CrearAsync(TipoDeLista.CanalesDeVenta, "TikTok", true, Cancelacion);
        var tiktok = await BuscarAsync(TipoDeLista.CanalesDeVenta, "TikTok");
        tiktok.EsVirtual.ShouldBeTrue();

        await _listas.CambiarVirtualAsync(tiktok.Id, false, Cancelacion);

        (await BuscarAsync(TipoDeLista.CanalesDeVenta, "TikTok")).EsVirtual.ShouldBeFalse();
    }

    [Fact]
    public async Task Desactivar_ElUltimoMetodoActivo_NoSePermite()
    {
        var metodos = await _listas.ListarAsync(TipoDeLista.MetodosDePago, Cancelacion);
        foreach (var metodo in metodos.SkipLast(1))
        {
            (await _listas.CambiarActivoAsync(TipoDeLista.MetodosDePago, metodo.Id, false, Cancelacion)).EsExitoso.ShouldBeTrue();
        }

        var resultado = await _listas.CambiarActivoAsync(TipoDeLista.MetodosDePago, metodos[^1].Id, false, Cancelacion);

        resultado.Error!.ShouldContain("al menos un método de pago activo");
    }

    [Fact]
    public async Task Mover_CambiaElOrden()
    {
        await CrearCategoriasAsync("Libretas", "Termos", "Vasos");
        var termos = await BuscarAsync(TipoDeLista.Categorias, "Termos");

        await _listas.MoverAsync(TipoDeLista.Categorias, termos.Id, -1, Cancelacion);

        (await _listas.ListarAsync(TipoDeLista.Categorias, Cancelacion)).Select(c => c.Nombre).ShouldBe(["Termos", "Libretas", "Vasos"]);
    }

    [Fact]
    public async Task Renombrar_CambiaElNombre()
    {
        await CrearCategoriasAsync("Vasos");
        var vasos = await BuscarAsync(TipoDeLista.Categorias, "Vasos");

        (await _listas.RenombrarAsync(TipoDeLista.Categorias, vasos.Id, "Vasos y tazas", Cancelacion)).EsExitoso.ShouldBeTrue();

        (await BuscarAsync(TipoDeLista.Categorias, "Vasos y tazas")).Id.ShouldBe(vasos.Id);
    }

    [Fact]
    public async Task Eliminar_SoloSiNoSeHaUsado()
    {
        await CrearCategoriasAsync("Libretas", "Vasos");
        var libretas = await BuscarAsync(TipoDeLista.Categorias, "Libretas");
        var vasos = await BuscarAsync(TipoDeLista.Categorias, "Vasos");
        var producto = Producto.Crear(
            new DatosDeProducto(null, "Libreta", libretas.Id, Money.De(10_000m), Money.De(30_000m), null), DateTime.Now).Valor;
        await new ProductoRepository(_baseDeDatos.ComoFabrica()).AgregarAsync(producto, null, Cancelacion);

        (await BuscarAsync(TipoDeLista.Categorias, "Libretas")).Usos.ShouldBe(1);
        (await _listas.EliminarAsync(TipoDeLista.Categorias, libretas.Id, Cancelacion)).Error!.ShouldContain("Desactívelo");
        (await _listas.EliminarAsync(TipoDeLista.Categorias, vasos.Id, Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _listas.ListarAsync(TipoDeLista.Categorias, Cancelacion)).ShouldNotContain(c => c.Nombre == "Vasos");
    }

    private async Task CrearCategoriasAsync(params string[] nombres)
    {
        foreach (string nombre in nombres)
        {
            (await _listas.CrearAsync(TipoDeLista.Categorias, nombre, false, Cancelacion)).EsExitoso.ShouldBeTrue();
        }
    }

    private async Task<ElementoDeLista> BuscarAsync(TipoDeLista tipo, string nombre) =>
        (await _listas.ListarAsync(tipo, Cancelacion)).Single(e => e.Nombre == nombre);
}
