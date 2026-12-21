using Ledger.Application.Configuracion;
using Ledger.Desktop.Configuracion;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Tests.Configuracion;

public sealed class ListasViewModelTests
{
    private readonly ListasFalsas _servicio = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly ListasViewModel _vm;

    public ListasViewModelTests() => _vm = new ListasViewModel(_servicio, _dialogos);

    [Fact]
    public async Task Cargar_MuestraCuantasVecesSeUso()
    {
        await _vm.CargarAsync();

        _vm.Elementos.Select(e => e.Usos).ShouldBe(["Usado en 5 pagos", "Sin usar todavía"]);
        _vm.Elementos[1].SePuedeBorrar.ShouldBeTrue();
    }

    [Fact]
    public void CambiarDeLista_CargaLaOtra()
    {
        _vm.EsCanales = true;

        _servicio.UltimoTipo.ShouldBe(TipoDeLista.CanalesDeVenta);
        _vm.Elementos.ShouldAllBe(e => e.EsCanal);
    }

    [Fact]
    public async Task Agregar_ConError_LoMuestraYConservaElNombre()
    {
        _vm.NombreNuevo = "Efectivo";

        await _vm.AgregarCommand.ExecuteAsync(null);

        _vm.Aviso.Mensaje.ShouldBe("Ya existe \"Efectivo\".");
        _vm.NombreNuevo.ShouldBe("Efectivo");
    }

    [Fact]
    public async Task Agregar_BienLimpiaElCampo()
    {
        _vm.NombreNuevo = "Nequi";

        await _vm.AgregarCommand.ExecuteAsync(null);

        _servicio.Creados.ShouldBe(["Nequi"]);
        _vm.NombreNuevo.ShouldBeEmpty();
    }

    [Fact]
    public async Task CambiarActivo_ConError_VuelveALeerLaListaParaDejarElInterruptorComoEstaba()
    {
        await _vm.CargarAsync();
        int lecturas = _servicio.Lecturas;
        _servicio.ErrorAlCambiarActivo = "No se puede desactivar el último método de pago.";

        await _vm.CambiarActivoCommand.ExecuteAsync(_vm.Elementos[0]);

        _vm.Aviso.Mensaje.ShouldBe(_servicio.ErrorAlCambiarActivo);
        _servicio.Lecturas.ShouldBe(lecturas + 1);
    }

    private sealed class ListasFalsas : IServicioDeListas
    {
        public TipoDeLista? UltimoTipo { get; private set; }

        public List<string> Creados { get; } = [];

        public int Lecturas { get; private set; }

        public string? ErrorAlCambiarActivo { get; set; }

        public Task<IReadOnlyList<ElementoDeLista>> ListarAsync(TipoDeLista tipo, CancellationToken cancellationToken = default)
        {
            UltimoTipo = tipo;
            Lecturas++;
            return Task.FromResult<IReadOnlyList<ElementoDeLista>>(
                [new(Guid.CreateVersion7(), "Efectivo", true, false, 1, 5), new(Guid.CreateVersion7(), "Transferencia", true, false, 2, 0)]);
        }

        public Task<Resultado> CrearAsync(TipoDeLista tipo, string? nombre, bool esVirtual, CancellationToken cancellationToken = default)
        {
            if (nombre == "Efectivo")
            {
                return Task.FromResult(Resultado.Fallo("Ya existe \"Efectivo\"."));
            }

            Creados.Add(nombre!);
            return Task.FromResult(Resultado.Exito());
        }

        public Task<Resultado> RenombrarAsync(TipoDeLista tipo, Guid id, string? nombre, CancellationToken cancellationToken = default) =>
            Task.FromResult(Resultado.Exito());

        public Task<Resultado> CambiarActivoAsync(TipoDeLista tipo, Guid id, bool activo, CancellationToken cancellationToken = default) =>
            Task.FromResult(ErrorAlCambiarActivo is null ? Resultado.Exito() : Resultado.Fallo(ErrorAlCambiarActivo));

        public Task<Resultado> CambiarVirtualAsync(Guid canalId, bool esVirtual, CancellationToken cancellationToken = default) =>
            Task.FromResult(Resultado.Exito());

        public Task<Resultado> MoverAsync(TipoDeLista tipo, Guid id, int direccion, CancellationToken cancellationToken = default) =>
            Task.FromResult(Resultado.Exito());

        public Task<Resultado> EliminarAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Resultado.Exito());
    }
}
