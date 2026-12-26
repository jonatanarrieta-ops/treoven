using System.Windows;
using Microsoft.Extensions.Logging.Abstractions;
using Treoven.Desktop.Ajustes;
using Treoven.Desktop.Common;
using Treoven.Desktop.Tests.Dobles;

namespace Treoven.Desktop.Tests.Ajustes;

// Vuelven elementos iguales a los de antes: con el envoltorio de WPF, el lector se quedaría con los que ya no están.
[Collection(nameof(AplicacionDePrueba))]
public sealed class ListasDeAjustesTests(AplicacionDePrueba aplicacion)
{
    private static readonly string[] BotonesDeCadaFila = ["Subir", "Bajar", "Cambiar el nombre de", "Eliminar", "Ofrecer"];

    [Fact]
    public void DespuesDeVolverALeer_LosLectoresVenCadaElementoDeLaLista()
    {
        var vm = new ListasViewModel(new ListasFalsas(), new DialogosFalsos());

        var leido = LeerTrasCadaPaso(() => new SeccionListas { DataContext = vm }, "Lista", vm.CargarAsync, vm.CargarAsync);

        leido.Where(e => e.SeVe).Select(e => e.Nombre).ShouldContain("Efectivo");
        leido.Where(e => e.SeVe).Select(e => e.Nombre).ShouldContain("Transferencia");
        leido.ShouldAllBe(e => !e.Nombre.Contains('{'));
        foreach (string boton in BotonesDeCadaFila)
        {
            leido.Where(e => e.EsBoton && e.SeVe).Select(e => e.Nombre).ShouldContain($"{boton} Transferencia");
        }

        leido.Where(e => e.EsBoton && e.SeVe).ShouldAllBe(e => e.Nombre.Length > 0);
    }

    [Fact]
    public void AlVolverALaPaletaDeAntes_LosLectoresVenElBotonDeCadaUna()
    {
        var vm = new ColoresViewModel(
            new MarcaDelNegocio(new ConfiguracionFalsa(), new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance));

        var leido = LeerTrasCadaPaso(
            () => new SelectorDePaleta { DataContext = vm }, "Fichas",
            vm.CargarAsync,
            () => vm.ElegirCommand.ExecuteAsync(vm.Opciones[1]),
            () => vm.ElegirCommand.ExecuteAsync(vm.Opciones[0]));

        leido.Where(e => e.SeVe && e.EsBoton).Select(e => e.Nombre).ShouldBe(vm.Opciones.Select(o => o.Nombre));
        leido.ShouldAllBe(e => !e.Nombre.Contains('{'));
    }

    private IReadOnlyList<ElementoLeido> LeerTrasCadaPaso(Func<UIElement> crear, string lista, params Func<Task>[] pasos)
    {
        IReadOnlyList<ElementoLeido> leido = [];
        aplicacion.Ejecutar(() =>
        {
            var ventana = new Window { Content = crear(), Width = 1000, Height = 800 };
            AplicacionDePrueba.Mostrar(ventana);
            try
            {
                foreach (var paso in pasos)
                {
                    paso().IsCompletedSuccessfully.ShouldBeTrue();
                    AplicacionDePrueba.Esperar();
                    leido = LectorDePantalla.Leer(ventana, lista);
                }
            }
            finally
            {
                ventana.Close();
            }
        });
        return leido;
    }
}
