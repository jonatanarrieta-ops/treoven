using Ledger.Application.Compras;
using Ledger.Application.Productos;
using Ledger.Domain.Common;
using Ledger.Domain.Compras;
using Ledger.Domain.Gastos;

namespace Ledger.Application.Gastos;

public interface IServicioDeGastos
{
    Task<ResultadoDeGastos> BuscarAsync(FiltroGastos filtro, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ListarConceptosAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken = default);

    Task<Resultado<Guid>> CrearAsync(GastoEditado datos, CancellationToken cancellationToken = default);

    Task<Resultado> EditarAsync(Guid id, GastoEditado datos, CancellationToken cancellationToken = default);

    Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default);

    // RF-GAS-04: los fijos del mes pasado cuyo concepto no está en este, uno por concepto. No guarda nada.
    Task<IReadOnlyList<FijoQueFalta>> ListarFijosQueFaltanAsync(CancellationToken cancellationToken = default);
}

public sealed class ServicioDeGastos(IGastoRepository repositorio, TimeProvider reloj) : IServicioDeGastos
{
    // La pantalla lo distingue de los demás errores: ya no hay qué corregir.
    public const string GastoNoExiste = "El gasto no existe.";

    public Task<ResultadoDeGastos> BuscarAsync(FiltroGastos filtro, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        return repositorio.BuscarAsync(filtro, cancellationToken);
    }

    public Task<IReadOnlyList<string>> ListarConceptosAsync(CancellationToken cancellationToken = default) =>
        repositorio.ListarConceptosAsync(cancellationToken);

    public Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken = default) =>
        repositorio.ListarProveedoresAsync(cancellationToken);

    public async Task<Resultado<Guid>> CrearAsync(GastoEditado datos, CancellationToken cancellationToken = default)
    {
        var armado = await ArmarAsync(datos, cancellationToken);
        if (!armado.EsExitoso)
        {
            return Resultado.Fallo<Guid>(armado.Error!);
        }

        var creado = Gasto.Crear(armado.Valor, reloj.GetLocalNow().DateTime);
        if (!creado.EsExitoso)
        {
            return Resultado.Fallo<Guid>(creado.Error!);
        }

        await repositorio.AgregarAsync(creado.Valor, cancellationToken);
        return Resultado.Exito(creado.Valor.Id);
    }

    public async Task<Resultado> EditarAsync(Guid id, GastoEditado datos, CancellationToken cancellationToken = default)
    {
        var gasto = await repositorio.ObtenerAsync(id, cancellationToken);
        if (gasto is null)
        {
            return Resultado.Fallo(GastoNoExiste);
        }

        var armado = await ArmarAsync(datos, cancellationToken);
        if (!armado.EsExitoso)
        {
            return Resultado.Fallo(armado.Error!);
        }

        var resultado = gasto.Actualizar(armado.Valor);
        if (resultado.EsExitoso)
        {
            await repositorio.ActualizarAsync(gasto, cancellationToken);
        }

        return resultado;
    }

    // Un gasto no mueve inventario ni saldos: si se registró por error se puede borrar.
    public async Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var gasto = await repositorio.ObtenerAsync(id, cancellationToken);
        if (gasto is null)
        {
            return Resultado.Fallo(GastoNoExiste);
        }

        await repositorio.EliminarAsync(gasto, cancellationToken);
        return Resultado.Exito();
    }

    public async Task<IReadOnlyList<FijoQueFalta>> ListarFijosQueFaltanAsync(CancellationToken cancellationToken = default)
    {
        var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().Date);
        var inicioDeMes = new DateOnly(hoy.Year, hoy.Month, 1);

        // De los dos meses y de los dos tipos: uno que este mes se anotó como variable también está.
        var gastos = await repositorio.ListarAsync(
            inicioDeMes.AddMonths(-1), inicioDeMes.AddMonths(1).AddDays(-1), cancellationToken);
        return
        [
            .. gastos
                .GroupBy(g => TextoDeBusqueda.Normalizar(g.Concepto))
                .Where(mismoConcepto => mismoConcepto.All(g => g.Fecha < inicioDeMes))
                .Select(mismoConcepto => mismoConcepto.FirstOrDefault(g => g.Tipo == TipoGasto.Fijo))
                .OfType<Gasto>()
                .Select(g => new FijoQueFalta(
                    g.Concepto, g.FechaEnMes(hoy.Year, hoy.Month), g.Valor.Valor, g.Proveedor?.Nombre, g.Nota))
                .OrderBy(f => f.Fecha),
        ];
    }

    private async Task<Resultado<DatosDeGasto>> ArmarAsync(GastoEditado datos, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(datos);

        Proveedor? proveedor = null;
        if (!string.IsNullOrWhiteSpace(datos.Proveedor))
        {
            var existente = await repositorio.BuscarProveedorAsync(TextoDeBusqueda.Normalizar(datos.Proveedor), cancellationToken);
            var obtenido = RegistroDeProveedores.ObtenerOCrear(existente, datos.Proveedor, contacto: null);
            if (!obtenido.EsExitoso)
            {
                return Resultado.Fallo<DatosDeGasto>(obtenido.Error!);
            }

            proveedor = obtenido.Valor;
        }

        return Resultado.Exito(new DatosDeGasto(
            datos.Tipo, datos.Concepto, datos.Fecha, Money.De(datos.Valor), proveedor, datos.Nota, datos.DeCaja));
    }
}
