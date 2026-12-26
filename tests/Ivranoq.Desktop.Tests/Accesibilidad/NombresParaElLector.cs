using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using Ivranoq.Desktop.Tests.Dobles;
using static Ivranoq.Desktop.Tests.Dobles.ArbolVisual;

namespace Ivranoq.Desktop.Tests.Accesibilidad;

internal static partial class NombresParaElLector
{
    private static readonly HashSet<AutomationControlType> LlevanNombre =
    [
        AutomationControlType.Button, AutomationControlType.SplitButton, AutomationControlType.Hyperlink,
        AutomationControlType.CheckBox, AutomationControlType.RadioButton, AutomationControlType.Edit,
        AutomationControlType.ComboBox, AutomationControlType.List, AutomationControlType.ListItem,
        AutomationControlType.DataGrid, AutomationControlType.DataItem, AutomationControlType.Calendar,
    ];

    // Revisa la ventana como se abre y después de cada cambio, y falla una sola vez con todo lo que encontró.
    public static void Revisar(Window ventana, params Action[] cambios)
    {
        var faltas = Faltas(ventana);
        foreach (var cambiar in cambios)
        {
            cambiar();
            AplicacionDePrueba.Esperar();
            faltas.AddRange(Faltas(ventana));
        }

        var distintas = faltas.Distinct().ToList();
        distintas.ShouldBeEmpty($"\n{string.Join('\n', distintas)}\n");
    }

    private static List<string> Faltas(Window ventana)
    {
        List<string> faltas = [.. FaltasEn(ventana)];
        faltas.AddRange(Descendientes<Popup>(ventana).Where(p => p is { IsOpen: true, Child: not null }).SelectMany(p => FaltasEn(p.Child)));
        foreach (var lista in Descendientes<ComboBox>(ventana).Where(c => c is { IsVisible: true, IsEnabled: true }).ToList())
        {
            faltas.AddRange(FaltasAlDesplegar(lista, ComboBox.IsDropDownOpenProperty));
        }

        foreach (var fecha in Descendientes<DatePicker>(ventana).Where(d => d is { IsVisible: true, IsEnabled: true }).ToList())
        {
            faltas.AddRange(FaltasAlDesplegar(fecha, DatePicker.IsDropDownOpenProperty));
        }

        return faltas;
    }

    private static List<string> FaltasAlDesplegar(Control control, DependencyProperty abierto)
    {
        control.SetCurrentValue(abierto, true);
        AplicacionDePrueba.Esperar();
        try
        {
            var desplegado = Descendientes<Popup>(control).Single(p => p.IsOpen);
            return [.. FaltasEn(desplegado.Child)];
        }
        finally
        {
            control.SetCurrentValue(abierto, false);
            AplicacionDePrueba.Esperar();
        }
    }

    // La raíz de un Popup puede ser un borde, que no tiene AutomationPeer propio.
    private static IEnumerable<string> FaltasEn(UIElement raiz) =>
        UIElementAutomationPeer.CreatePeerForElement(raiz) is { } elemento
            ? Recorrer(elemento, raiz)
            : Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(raiz))
                .Select(i => VisualTreeHelper.GetChild(raiz, i)).OfType<UIElement>().SelectMany(FaltasEn);

    private static IEnumerable<string> Recorrer(AutomationPeer elemento, UIElement cercano)
    {
        if (elemento is UIElementAutomationPeer { Owner: var control })
        {
            // Las flechas de una barra de desplazamiento no reciben el foco.
            if (!control.IsVisible || control is ScrollBar)
            {
                yield break;
            }

            cercano = control;
        }

        string nombre = elemento.GetName();
        if (NombreQueNoSirve().IsMatch(nombre))
        {
            yield return $"{Describir(elemento, cercano)} dice \"{nombre}\"";
        }
        else if (string.IsNullOrWhiteSpace(nombre) && DebeLlevarNombre(elemento, cercano))
        {
            yield return $"{Describir(elemento, cercano)} no tiene nombre";
        }

        // Sin esto devolvería los hijos que tenía antes del último cambio.
        elemento.ResetChildrenCache();
        foreach (string falta in (elemento.GetChildren() ?? []).SelectMany(h => Recorrer(h, cercano)))
        {
            yield return falta;
        }
    }

    private static bool DebeLlevarNombre(AutomationPeer elemento, UIElement control) =>
        LlevanNombre.Contains(elemento.GetAutomationControlType()) || elemento is DatePickerAutomationPeer && control is DatePicker;

    private static string Describir(AutomationPeer elemento, UIElement control)
    {
        var dentroDe = new List<string>();
        for (DependencyObject? padre = control; padre is not null; padre = VisualTreeHelper.GetParent(padre))
        {
            if (padre is FrameworkElement { Name: { Length: > 0 } id } || padre is UserControl or Page)
            {
                dentroDe.Add((padre as FrameworkElement)?.Name is { Length: > 0 } nombre ? nombre : padre.GetType().Name);
            }
        }

        return $"{elemento.GetAutomationControlType()} {control.GetType().Name}{Enlace(control)} en {string.Join(" < ", dentroDe)}";
    }

    // Distingue dos campos iguales de la misma ventana.
    private static string Enlace(UIElement control)
    {
        var valores = control.GetLocalValueEnumerator();
        while (valores.MoveNext())
        {
            if (valores.Current.Value is BindingExpression { ParentBinding.Path: { } ruta })
            {
                return $" ({ruta.Path})";
            }
        }

        return string.Empty;
    }

    // "Ivranoq.Desktop.Ajustes.NegocioViewModel", el texto de un record ("Opcion { Id = , Nombre = Todos }") o el inglés
    // que WPF pone en las flechas del calendario. Con ":" al principio, el control que da el nombre no tiene uno.
    [GeneratedRegex(@"^(Ivranoq|System|Wpf|MS)\.|^\w+ \{ |^(Previous|Next)$|^:")]
    private static partial Regex NombreQueNoSirve();
}
