using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Media;
using Ledger.Desktop.Common;
using Ledger.Desktop.Productos;

namespace Ledger.Desktop.Inventario;

public sealed record PuntoDeExistencias(DateTime Fecha, int Unidades);

// La escalera de unidades en el tiempo, con la línea del mínimo. Se dibuja con WPF, sin bibliotecas de gráficos.
public sealed class GraficoDeExistencias : FrameworkElement
{
    private const int PuntosParaDibujar = 2;
    private const int Fechas = 4;
    private const double TamanoDeLetra = 11;
    private const double Separacion = 4;

    // Lo que una letra puede salirse de su ancho.
    private const double Borde = 1;

    public static readonly DependencyProperty PuntosProperty = Registrar<IReadOnlyList<PuntoDeExistencias>?>(nameof(Puntos), null);
    public static readonly DependencyProperty MinimoProperty = Registrar<int?>(nameof(Minimo), null);
    public static readonly DependencyProperty DesdeProperty = Registrar(nameof(Desde), default(DateTime));
    public static readonly DependencyProperty HastaProperty = Registrar(nameof(Hasta), default(DateTime));
    public static readonly DependencyProperty HoyProperty = Registrar(nameof(Hoy), default(DateTime));
    public static readonly DependencyProperty BrochaLineaProperty = Registrar<Brush?>(nameof(BrochaLinea), Brushes.SteelBlue);
    public static readonly DependencyProperty BrochaRellenoProperty = Registrar<Brush?>(nameof(BrochaRelleno), Brushes.AliceBlue);
    public static readonly DependencyProperty BrochaMinimoProperty = Registrar<Brush?>(nameof(BrochaMinimo), Brushes.Orange);
    public static readonly DependencyProperty BrochaTextoProperty = Registrar<Brush?>(nameof(BrochaTexto), Brushes.DimGray);
    public static readonly DependencyProperty BrochaTextoMinimoProperty = Registrar<Brush?>(nameof(BrochaTextoMinimo), Brushes.SaddleBrown);

    // En orden de fecha; el primero está en Desde.
    public IReadOnlyList<PuntoDeExistencias>? Puntos
    {
        get => (IReadOnlyList<PuntoDeExistencias>?)GetValue(PuntosProperty);
        set => SetValue(PuntosProperty, value);
    }

    public int? Minimo
    {
        get => (int?)GetValue(MinimoProperty);
        set => SetValue(MinimoProperty, value);
    }

    public DateTime Desde
    {
        get => (DateTime)GetValue(DesdeProperty);
        set => SetValue(DesdeProperty, value);
    }

    public DateTime Hasta
    {
        get => (DateTime)GetValue(HastaProperty);
        set => SetValue(HastaProperty, value);
    }

    // Para escribir "hoy" en vez de la fecha.
    public DateTime Hoy
    {
        get => (DateTime)GetValue(HoyProperty);
        set => SetValue(HoyProperty, value);
    }

    public Brush? BrochaLinea
    {
        get => (Brush?)GetValue(BrochaLineaProperty);
        set => SetValue(BrochaLineaProperty, value);
    }

    public Brush? BrochaRelleno
    {
        get => (Brush?)GetValue(BrochaRellenoProperty);
        set => SetValue(BrochaRellenoProperty, value);
    }

    public Brush? BrochaMinimo
    {
        get => (Brush?)GetValue(BrochaMinimoProperty);
        set => SetValue(BrochaMinimoProperty, value);
    }

    public Brush? BrochaTexto
    {
        get => (Brush?)GetValue(BrochaTextoProperty);
        set => SetValue(BrochaTextoProperty, value);
    }

    public Brush? BrochaTextoMinimo
    {
        get => (Brush?)GetValue(BrochaTextoMinimoProperty);
        set => SetValue(BrochaTextoMinimoProperty, value);
    }

    // Lo que dice un lector de pantalla: "De 15 a 26 unidades; mínimo 6".
    public string Lectura => Puntos is { Count: >= PuntosParaDibujar } puntos
        ? $"De {puntos[0].Unidades:N0} a {GrupoDeBodega.EnUnidades(puntos[^1].Unidades)}{(Minimo > 0 ? $"; mínimo {Minimo:N0}" : null)}"
        : string.Empty;

    // Lo más alto de la escala: un número redondo cuya mitad también es entera.
    public static long TopeDe(int maximo)
    {
        for (long potencia = 1; ; potencia *= 10)
        {
            foreach (int decimas in (ReadOnlySpan<int>)[10, 15, 20, 30, 40, 50, 60, 80])
            {
                long tope = decimas * potencia / 10;
                if (tope >= maximo && tope % 2 == 0)
                {
                    return tope;
                }
            }
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ImagenLeida(this);

    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        if (Puntos is not { Count: >= PuntosParaDibujar } puntos)
        {
            return;
        }

        long tope = TopeDe(Math.Max(puntos.Max(p => p.Unidades), Minimo ?? 0));
        FormattedText[] escala = [.. new[] { 0, tope / 2, tope }.Select(v => Texto($"{v:N0}", BrochaTexto))];
        double altoDeLetra = escala[0].Height;
        double margen = Borde + escala.Max(t => t.Width) + (2 * Separacion);
        double altoLibre = ActualHeight - (1.5 * altoDeLetra) - Separacion - (2 * Borde);
        if (ActualWidth <= margen + Borde || altoLibre <= 0)
        {
            return;
        }

        var area = new Rect(margen, altoDeLetra / 2, ActualWidth - margen - Borde, altoLibre);
        var linea = Escalera(puntos, area, tope, cerrada: false);
        var lapiz = new Pen(BrochaLinea, 2.2) { LineJoin = PenLineJoin.Round };
        drawingContext.DrawGeometry(BrochaRelleno, null, Escalera(puntos, area, tope, cerrada: true));
        DibujarMinimo(drawingContext, area, tope, rotulo => linea.StrokeContainsWithDetail(lapiz, new RectangleGeometry(rotulo)) == IntersectionDetail.Empty);
        drawingContext.DrawGeometry(null, lapiz, linea);
        for (int i = 0; i < escala.Length; i++)
        {
            double centro = area.Bottom - (area.Height * i / (escala.Length - 1));
            drawingContext.DrawText(escala[i], new Point(margen - (2 * Separacion) - escala[i].Width, centro - (altoDeLetra / 2)));
        }

        DibujarFechas(drawingContext, area);
    }

    private StreamGeometry Escalera(IReadOnlyList<PuntoDeExistencias> puntos, Rect area, long tope, bool cerrada)
    {
        double duracion = Math.Max(1, (Hasta - Desde).Ticks);
        double X(PuntoDeExistencias p) => area.Left + (area.Width * Math.Clamp((p.Fecha - Desde).Ticks / duracion, 0, 1));
        double Y(PuntoDeExistencias p) => AlturaDe(p.Unidades, area, tope);

        var geometria = new StreamGeometry();
        using (var trazo = geometria.Open())
        {
            trazo.BeginFigure(new Point(X(puntos[0]), Y(puntos[0])), isFilled: cerrada, isClosed: cerrada);
            for (int i = 1; i < puntos.Count; i++)
            {
                trazo.LineTo(new Point(X(puntos[i]), Y(puntos[i - 1])), isStroked: true, isSmoothJoin: true);
                trazo.LineTo(new Point(X(puntos[i]), Y(puntos[i])), isStroked: true, isSmoothJoin: true);
            }

            trazo.LineTo(new Point(area.Right, Y(puntos[^1])), isStroked: true, isSmoothJoin: true);
            if (cerrada)
            {
                trazo.LineTo(area.BottomRight, isStroked: true, isSmoothJoin: true);
                trazo.LineTo(new Point(X(puntos[0]), area.Bottom), isStroked: true, isSmoothJoin: true);
            }
        }

        geometria.Freeze();
        return geometria;
    }

    // El rótulo va debajo de su línea, al empezar. Si no cabe o la escalera lo taparía, encima o al otro extremo.
    private void DibujarMinimo(DrawingContext contexto, Rect area, long tope, Func<Rect, bool> estaLibre)
    {
        if (Minimo is not (> 0 and int minimo))
        {
            return;
        }

        double y = AlturaDe(minimo, area, tope);
        contexto.DrawLine(
            new Pen(BrochaMinimo, 1) { DashStyle = new DashStyle([4, 4], 0) }, new Point(area.Left, y), new Point(area.Right, y));

        var texto = Texto($"Mínimo {minimo:N0}", BrochaTextoMinimo);
        var sitios = new[] { area.Left + Separacion, area.Right - Separacion - texto.Width }
            .SelectMany(x => new[] { y + 1, y - texto.Height - 1 }
                .Select(arriba => new Rect(x, arriba, texto.Width, texto.Height)))
            .Where(r => r.Top >= 0 && r.Bottom <= area.Bottom)
            .OrderByDescending(estaLibre)
            .ToList();
        if (sitios.Count > 0)
        {
            contexto.DrawText(texto, sitios[0].TopLeft);
        }
    }

    // De un mismo día se escriben las horas. Dos rótulos iguales no dicen nada: queda el del extremo.
    private void DibujarFechas(DrawingContext contexto, Rect area)
    {
        bool mismoDia = Desde.Date == Hasta.Date;
        var hoy = DateOnly.FromDateTime(Hoy);
        string Rotulo(DateTime momento) => mismoDia ? FechasEnTexto.Hora(momento)
            : momento.Date == Hoy.Date ? "hoy"
            : FechasEnTexto.DiaCorto(DateOnly.FromDateTime(momento), hoy);

        var escritos = new HashSet<string>();
        foreach (int i in (ReadOnlySpan<int>)[Fechas - 1, 0, 1, 2])
        {
            double parte = (double)i / (Fechas - 1);
            string rotulo = Rotulo(i == Fechas - 1 ? Hasta : Desde + ((Hasta - Desde) * parte));
            if (escritos.Add(rotulo))
            {
                // El primero empieza en el borde, el último termina en él y los demás van centrados.
                var texto = Texto(rotulo, BrochaTexto);
                double corrido = i == 0 ? 0 : i == Fechas - 1 ? texto.Width : texto.Width / 2;
                contexto.DrawText(texto, new Point(area.Left + (area.Width * parte) - corrido, area.Bottom + Separacion));
            }
        }
    }

    private static double AlturaDe(int unidades, Rect area, long tope) => area.Bottom - (area.Height * unidades / tope);

    private FormattedText Texto(string texto, Brush? brocha) => new(
        texto,
        CultureInfo.CurrentCulture,
        FlowDirection.LeftToRight,
        new Typeface(TextElement.GetFontFamily(this), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
        TamanoDeLetra,
        brocha,
        VisualTreeHelper.GetDpi(this).PixelsPerDip);

    private static DependencyProperty Registrar<T>(string nombre, T valorPorDefecto) =>
        DependencyProperty.Register(
            nombre,
            typeof(T),
            typeof(GraficoDeExistencias),
            new FrameworkPropertyMetadata(valorPorDefecto, FrameworkPropertyMetadataOptions.AffectsRender));

    private sealed class ImagenLeida(GraficoDeExistencias grafico) : FrameworkElementAutomationPeer(grafico)
    {
        protected override string GetNameCore() => ((GraficoDeExistencias)Owner).Lectura;

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
    }
}
