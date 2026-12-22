using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Ledger.Desktop.Tema;
using Ledger.Domain.Configuracion;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;
using Wpf.Ui.Markup;

namespace Ledger.Desktop.Tests.Tema;

// Mientras exista la Application, las demás pruebas verían Application.Current: esta corre sola.
[CollectionDefinition(nameof(AplicadorDeTemaTests), DisableParallelization = true)]
[Collection(nameof(AplicadorDeTemaTests))]
public class AplicadorDeTemaTests
{
    // Única prueba que crea una Application: WPF admite una por proceso.
    [Fact]
    public void Aplicar_CadaPaleta_RepintaLoQueYaEstaAbierto()
    {
        Exception? error = null;
        var hilo = new Thread(() =>
        {
            try
            {
                ComprobarCadaPaleta();
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        hilo.SetApartmentState(ApartmentState.STA);
        hilo.Start();
        hilo.Join(TimeSpan.FromMinutes(1)).ShouldBeTrue("El hilo de la interfaz no terminó.");

        if (error is not null)
        {
            ExceptionDispatchInfo.Throw(error);
        }
    }

    private static void ComprobarCadaPaleta()
    {
        var app = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        try
        {
            // Los mismos diccionarios que App.xaml.
            var diccionarios = app.Resources.MergedDictionaries;
            diccionarios.Add(new ThemesDictionary { Theme = ApplicationTheme.Light });
            diccionarios.Add(new ControlsDictionary());
            foreach (var ruta in new[]
                     {
                         "Tema/Superficies.xaml", "Tema/Estilos.xaml", "Tema/Controles.xaml",
                         "Ventas/RecursosDeVentas.xaml",
                     })
            {
                diccionarios.Add(new ResourceDictionary
                {
                    Source = new Uri($"pack://application:,,,/Ledger;component/{ruta}"),
                });
            }

            var boton = new Wpf.Ui.Controls.Button { Content = "Guardar", Appearance = ControlAppearance.Primary };
            var borde = new Border { Height = 40 };
            borde.SetResourceReference(Border.BackgroundProperty, "BrochaMarca");
            var ventana = new Window
            {
                Content = new StackPanel { Children = { boton, borde } },
                Left = -5000,
                Top = -5000,
                Width = 300,
                Height = 200,
                WindowStartupLocation = WindowStartupLocation.Manual,
                ShowInTaskbar = false,
                ShowActivated = false,
            };
            ventana.Show();
            int cantidad = diccionarios.Count;
            var aplicador = new AplicadorDeTema();

            foreach (var p in Paletas.Todas)
            {
                aplicador.Aplicar(p.Paleta);
                Esperar();

                Color(boton.Background).ShouldBe(p.Principal, p.Nombre);
                Color(borde.Background).ShouldBe(p.Principal, p.Nombre);
                diccionarios.Count.ShouldBe(cantidad, p.Nombre);
            }

            ventana.Close();
        }
        finally
        {
            app.Shutdown();
            Esperar();
        }
    }

    private static Color Color(Brush brocha) => brocha.ShouldBeOfType<SolidColorBrush>().Color;

    private static void Esperar() =>
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
}
