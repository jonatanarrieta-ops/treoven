using Treoven.Application.Configuracion;
using Treoven.Desktop.Ajustes;
using Treoven.Desktop.Asistente;
using Treoven.Desktop.Common;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Domain.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace Treoven.Desktop.Tests.Asistente;

public abstract class PruebasDelAsistente
{
    private protected const string Nombre = "Moda Urbana";
    private protected const string Clave = "Nueva-1234";

    private protected readonly ConfiguracionFalsa _configuracion = new();
    private protected readonly AccesoFalso _acceso = new();
    private protected readonly AsistenteFalso _asistente = new();
    private protected readonly MarcaDelNegocio _marca;
    private protected readonly AsistenteViewModel _vm;
    private protected bool _termino;

    private protected PruebasDelAsistente()
    {
        _acceso.AlConfigurar = (nombre, _, _) =>
        {
            _configuracion.Identidad = _configuracion.Identidad with { NombreNegocio = nombre };
            return Task.FromResult(Resultado.Exito(AccesoFalso.CodigoGenerado));
        };
        _marca = new MarcaDelNegocio(_configuracion, new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance);
        _vm = new AsistenteViewModel(
            _acceso,
            _asistente,
            _marca,
            new LogoViewModel(_marca, new DialogosFalsos()),
            new ColoresViewModel(_marca),
            new DatosDelReciboViewModel());
        _vm.Terminado += (_, _) => _termino = true;
    }

    private protected Task ContinuarAsync() => _vm.ContinuarCommand.ExecuteAsync(null);

    private protected Task CrearContrasenaAsync()
    {
        _vm.Contrasena = Clave;
        _vm.Confirmacion = Clave;
        return ContinuarAsync();
    }

    private protected async Task LlegarAsync(PasoDelAsistente destino)
    {
        await _vm.InicializarAsync(EstadoDelAsistente.SinEmpezar);
        _vm.NombreNegocio = Nombre;
        while (_vm.Paso != destino)
        {
            switch (_vm.Paso)
            {
                case PasoDelAsistente.Contrasena:
                    await CrearContrasenaAsync();
                    continue;
                case PasoDelAsistente.Codigo:
                    _vm.CodigoAnotado = true;
                    break;
                case PasoDelAsistente.TipoDeTienda:
                    _vm.TiendaElegida = _vm.Tiendas.Single(t => t.Tipo == TipoDeTienda.RopaYCalzado);
                    break;
            }

            await ContinuarAsync();
        }
    }
}
