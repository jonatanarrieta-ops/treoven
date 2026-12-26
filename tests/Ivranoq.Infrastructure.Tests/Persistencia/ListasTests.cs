using Ivranoq.Application.Configuracion;
using Ivranoq.Application.Ventas;
using Ivranoq.Domain.Common;
using Ivranoq.Domain.Productos;
using Ivranoq.Infrastructure.Persistencia.Configuraciones;
using Ivranoq.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Ivranoq.Infrastructure.Tests.Persistencia;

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
        tiktok.Marcado.ShouldBeTrue();

        (await _listas.CambiarMarcaAsync(TipoDeLista.CanalesDeVenta, tiktok.Id, false, Cancelacion)).EsExitoso.ShouldBeTrue();

        (await BuscarAsync(TipoDeLista.CanalesDeVenta, "TikTok")).Marcado.ShouldBeFalse();
    }

    [Fact]
    public async Task BaseNueva_SoloEfectivoVaAlCajon()
    {
        var metodos = await _listas.ListarAsync(TipoDeLista.MetodosDePago, Cancelacion);

        metodos.Count.ShouldBe(5);
        metodos.Where(m => m.Marcado).Select(m => m.Nombre).ShouldBe(["Efectivo"]);
    }

    [Fact]
    public async Task Metodo_SeCreaMarcadoComoEfectivo()
    {
        await _listas.CrearAsync(TipoDeLista.MetodosDePago, "Dólares", true, Cancelacion);

        (await BuscarAsync(TipoDeLista.MetodosDePago, "Dólares")).Marcado.ShouldBeTrue();
    }

    [Fact]
    public async Task CambiarMarca_DeUnMetodo_NoCambiaLosPagosAnteriores()
    {
        var repositorio = new VentaRepository(_baseDeDatos.ComoFabrica());
        var ventas = new ServicioDeVentas(repositorio, TimeProvider.System);
        Guid libreta = await CrearProductoAsync(categoriaId: null, stock: 5);
        Guid antes = await VenderConNequiAsync(ventas, libreta);

        (await _listas.CambiarMarcaAsync(TipoDeLista.MetodosDePago, CatalogosIniciales.Nequi, true, Cancelacion))
            .EsExitoso.ShouldBeTrue();

        (await BuscarAsync(TipoDeLista.MetodosDePago, "Nequi")).Marcado.ShouldBeTrue();
        Guid despues = await VenderConNequiAsync(ventas, libreta);
        (await repositorio.ObtenerAsync(antes, Cancelacion))!.Pagos.Single().EnEfectivo.ShouldBeFalse();
        (await repositorio.ObtenerAsync(despues, Cancelacion))!.Pagos.Single().EnEfectivo.ShouldBeTrue();
    }

    [Fact]
    public async Task CambiarMarca_DeUnaCategoria_Falla()
    {
        await CrearCategoriasAsync("Vasos");
        var vasos = await BuscarAsync(TipoDeLista.Categorias, "Vasos");

        (await _listas.CambiarMarcaAsync(TipoDeLista.Categorias, vasos.Id, true, Cancelacion)).Error
            .ShouldBe("Las categorías no llevan esa marca.");
        (await _listas.CambiarMarcaAsync(TipoDeLista.MetodosDePago, vasos.Id, true, Cancelacion)).Error
            .ShouldBe("Ese elemento ya no existe.");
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
    public async Task Subir_CambiaElOrden()
    {
        await CrearCategoriasAsync("Libretas", "Termos", "Vasos");
        var termos = await BuscarAsync(TipoDeLista.Categorias, "Termos");

        await _listas.SubirAsync(TipoDeLista.Categorias, termos.Id, Cancelacion);

        (await _listas.ListarAsync(TipoDeLista.Categorias, Cancelacion)).Select(c => c.Nombre).ShouldBe(["Termos", "Libretas", "Vasos"]);
    }

    [Fact]
    public async Task Bajar_CambiaElOrden()
    {
        await CrearCategoriasAsync("Libretas", "Termos", "Vasos");
        var termos = await BuscarAsync(TipoDeLista.Categorias, "Termos");

        await _listas.BajarAsync(TipoDeLista.Categorias, termos.Id, Cancelacion);

        (await _listas.ListarAsync(TipoDeLista.Categorias, Cancelacion)).Select(c => c.Nombre).ShouldBe(["Libretas", "Vasos", "Termos"]);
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
        await CrearProductoAsync(libretas.Id, stock: 0);

        (await BuscarAsync(TipoDeLista.Categorias, "Libretas")).Usos.ShouldBe(1);
        (await _listas.EliminarAsync(TipoDeLista.Categorias, libretas.Id, Cancelacion)).Error!.ShouldContain("Desactívelo");
        (await _listas.EliminarAsync(TipoDeLista.Categorias, vasos.Id, Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _listas.ListarAsync(TipoDeLista.Categorias, Cancelacion)).ShouldNotContain(c => c.Nombre == "Vasos");
    }

    private async Task<Guid> CrearProductoAsync(Guid? categoriaId, int stock)
    {
        var producto = Producto.Crear(
            new DatosDeProducto(null, "Libreta", categoriaId, Money.De(10_000m), Money.De(30_000m), null), DateTime.Now).Valor;
        var stockInicial = stock == 0 ? null : producto.RegistrarStockInicial(stock, DateTime.Now).Valor;
        await new ProductoRepository(_baseDeDatos.ComoFabrica()).AgregarAsync(producto, stockInicial, Cancelacion);
        return producto.Id;
    }

    private static async Task<Guid> VenderConNequiAsync(ServicioDeVentas ventas, Guid productoId) =>
        (await ventas.RegistrarAsync(
            new NuevaVenta(null, null, CatalogosIniciales.Tienda, false, null, CatalogosIniciales.Nequi, 0m,
                [new LineaVentaNueva(productoId, 1, 30_000m)], null),
            Cancelacion)).Valor.Id;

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
