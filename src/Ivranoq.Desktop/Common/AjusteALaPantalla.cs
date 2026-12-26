using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Ivranoq.Desktop.Common;

public static partial class AjusteALaPantalla
{
    // MONITOR_DEFAULTTONULL de Windows.
    private const uint SinPantallaPorDefecto = 0;

    public static readonly DependencyProperty ActivoProperty = DependencyProperty.RegisterAttached(
        "Activo", typeof(bool), typeof(AjusteALaPantalla), new PropertyMetadata(false, AlActivar));

    public static bool GetActivo(Window ventana) => (bool)(ventana?.GetValue(ActivoProperty) ?? false);

    public static void SetActivo(Window ventana, bool valor) => ventana?.SetValue(ActivoProperty, valor);

    public static Rect Ajustar(Rect ventana, Rect area)
    {
        double ancho = Math.Min(ventana.Width, area.Width);
        double alto = Math.Min(ventana.Height, area.Height);
        return new Rect(
            Math.Max(area.Left, Math.Min(ventana.Left, area.Right - ancho)),
            Math.Max(area.Top, Math.Min(ventana.Top, area.Bottom - alto)),
            ancho,
            alto);
    }

    public static void Acomodar(Window ventana, Rect area)
    {
        ArgumentNullException.ThrowIfNull(ventana);

        ventana.MinWidth = Math.Min(ventana.MinWidth, area.Width);
        ventana.MinHeight = Math.Min(ventana.MinHeight, area.Height);
        var actual = new Rect(
            ventana.Left,
            ventana.Top,
            Medida(ventana.ActualWidth, ventana.Width),
            Medida(ventana.ActualHeight, ventana.Height));
        var nuevo = Ajustar(actual, area);
        if (nuevo.Width < actual.Width)
        {
            ventana.Width = nuevo.Width;
        }

        if (EsDeTamanoFijo(ventana))
        {
            // Su contenido la hace crecer sola, por ejemplo con un aviso. En las demás, el máximo no dejaría maximizarlas.
            ventana.MaxHeight = Math.Min(ventana.MaxHeight, area.Height);
        }
        else if (nuevo.Height < actual.Height)
        {
            ventana.Height = nuevo.Height;
        }

        (ventana.Left, ventana.Top) = (nuevo.Left, nuevo.Top);
    }

    private static bool EsDeTamanoFijo(Window ventana) => ventana.ResizeMode == ResizeMode.NoResize;

    // Al crearse, la ventana todavía no tiene medida real, y si la da su contenido tampoco hay una pedida.
    private static double Medida(double actual, double pedida) =>
        actual > 0 ? actual : double.IsNaN(pedida) ? 0 : pedida;

    private static void AlActivar(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Window ventana || e.NewValue is not true)
        {
            return;
        }

        ventana.SourceInitialized += (_, _) => Acomodar(ventana);
        ventana.SizeChanged += (_, _) => AcomodarSiEsFija();

        void AcomodarSiEsFija()
        {
            if (EsDeTamanoFijo(ventana))
            {
                Acomodar(ventana);
            }
        }
    }

    private static void Acomodar(Window ventana)
    {
        var datos = new DatosDeLaPantalla { Tamano = Marshal.SizeOf<DatosDeLaPantalla>() };
        if (GetMonitorInfo(MonitorFromWindow(new WindowInteropHelper(ventana).Handle, SinPantallaPorDefecto), ref datos))
        {
            var escala = VisualTreeHelper.GetDpi(ventana);
            var util = datos.Util;
            Acomodar(ventana, new Rect(
                new Point(util.Izquierda / escala.DpiScaleX, util.Arriba / escala.DpiScaleY),
                new Point(util.Derecha / escala.DpiScaleX, util.Abajo / escala.DpiScaleY)));
        }
    }

    [LibraryImport("user32.dll")]
    private static partial nint MonitorFromWindow(nint ventana, uint opciones);

    [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetMonitorInfo(nint pantalla, ref DatosDeLaPantalla datos);

    private struct Marco
    {
        public int Izquierda;
        public int Arriba;
        public int Derecha;
        public int Abajo;
    }

    // MONITORINFO de Windows.
    private struct DatosDeLaPantalla
    {
        public int Tamano;
        public Marco Entera;
        public Marco Util;
        public uint Opciones;
    }
}
