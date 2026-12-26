using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Treoven.Desktop.Tests.Dobles;

internal sealed record ElementoLeido(string Nombre, bool EsBoton, bool SeVe);

// Por la automatización de Windows y desde otro hilo: sin un lector conectado, WPF no actualiza los AutomationPeer que ya entregó.
internal static class LectorDePantalla
{
    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(30);

    public static IReadOnlyList<ElementoLeido> Leer(Window ventana, string nombre)
    {
        var identificador = new WindowInteropHelper(ventana).Handle;
        var lectura = Task.Run(() => Recorrer(AutomationElement.FromHandle(identificador)
            .FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, nombre))
            .ShouldNotBeNull($"El lector no encuentra {nombre}.")).ToList());

        Atender(lectura);
        return lectura.GetAwaiter().GetResult();
    }

    // Para uno solo basta con su AutomationPeer, que se crea al pedirlo.
    public static string NombreDelEnfocado() =>
        UIElementAutomationPeer.CreatePeerForElement((UIElement)Keyboard.FocusedElement).GetName();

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
