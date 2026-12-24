using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Ledger.Desktop.Tests.Dobles;

internal sealed record ElementoLeido(string Nombre, bool EsBoton, bool SeVe);

// Lee la ventana como un lector de pantalla: por la automatización de Windows y desde otro hilo. Recorrer los
// AutomationPeer dentro de la prueba no sirve: sin un lector conectado, WPF no actualiza los que ya entregó.
internal static class LectorDePantalla
{
    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(30);

    // Lo que hay dentro del elemento con ese x:Name.
    public static IReadOnlyList<ElementoLeido> Leer(Window ventana, string nombre)
    {
        var identificador = new WindowInteropHelper(ventana).Handle;
        var lectura = Task.Run(() => Recorrer(AutomationElement.FromHandle(identificador)
            .FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, nombre))
            .ShouldNotBeNull($"El lector no encuentra {nombre}.")).ToList());

        Atender(lectura);
        return lectura.GetAwaiter().GetResult();
    }

    // Lo que diría al llegar a donde está el teclado. Para uno solo basta con el suyo, que se crea al pedirlo.
    public static string NombreDelEnfocado() =>
        UIElementAutomationPeer.CreatePeerForElement((UIElement)Keyboard.FocusedElement).GetName();

    // Lo que diría sin que el teclado llegue ahí, mientras pasa algo: los avisos de las regiones vivas, hasta oír el esperado.
    public static IReadOnlyList<string> LoQueAvisa(Window ventana, string esperado, Action accion)
    {
        var identificador = new WindowInteropHelper(ventana).Handle;
        var dichos = new ConcurrentQueue<string>();
        AutomationEventHandler anotar = (origen, _) => dichos.Enqueue(((AutomationElement)origen).Current.Name);
        Atender(Task.Run(() => Automation.AddAutomationEventHandler(
            AutomationElementIdentifiers.LiveRegionChangedEvent, AutomationElement.FromHandle(identificador), TreeScope.Subtree, anotar)));
        try
        {
            accion();

            // El aviso llega por otro hilo, y al preguntar el nombre responde este.
            Atender(Task.Run(() => SpinWait.SpinUntil(() => dichos.Contains(esperado), TimeSpan.FromSeconds(5))));
        }
        finally
        {
            Atender(Task.Run(() => Automation.RemoveAutomationEventHandler(
                AutomationElementIdentifiers.LiveRegionChangedEvent, AutomationElement.FromHandle(identificador), anotar)));
        }

        return [.. dichos];
    }

    // Quien responde al lector es este mismo hilo: tiene que seguir atendiendo mientras espera.
    private static void Atender(Task tarea)
    {
        var espera = new DispatcherFrame();
        tarea.WaitAsync(Limite).ContinueWith(_ => espera.Continue = false, TaskScheduler.Default);
        Dispatcher.PushFrame(espera);
        tarea.IsCompleted.ShouldBeTrue("El lector no terminó.");
        tarea.GetAwaiter().GetResult();
    }

    private static IEnumerable<ElementoLeido> Recorrer(AutomationElement raiz)
    {
        var caminante = TreeWalker.RawViewWalker;
        for (var hijo = caminante.GetFirstChild(raiz); hijo is not null; hijo = caminante.GetNextSibling(hijo))
        {
            var datos = hijo.Current;
            yield return new ElementoLeido(datos.Name, datos.ControlType == ControlType.Button, !datos.IsOffscreen);
            foreach (var elemento in Recorrer(hijo))
            {
                yield return elemento;
            }
        }
    }
}
