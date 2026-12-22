using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Common;

// Ícono en un cuadro de color, etiqueta, valor grande y una línea de detalle. Con comando, toda la tarjeta se toca.
public partial class TarjetaIndicador
{
    public static readonly DependencyProperty EtiquetaProperty = Registrar(nameof(Etiqueta), string.Empty);

    public static readonly DependencyProperty ValorProperty = Registrar(nameof(Valor), string.Empty);

    public static readonly DependencyProperty DetalleProperty = Registrar<string?>(nameof(Detalle), null);

    public static readonly DependencyProperty IconoProperty = Registrar(nameof(Icono), SymbolRegular.Info24);

    public static readonly DependencyProperty TonoProperty = Registrar(nameof(Tono), Tono.Marca);

    public static readonly DependencyProperty ColorValorProperty = Registrar<Brush?>(nameof(ColorValor), null);

    public static readonly DependencyProperty ColorDetalleProperty = Registrar<Brush?>(nameof(ColorDetalle), null);

    public static readonly DependencyProperty CommandProperty = Registrar<ICommand?>(nameof(Command), null);

    public TarjetaIndicador()
    {
        InitializeComponent();
        Actualizar();
    }

    public string Etiqueta
    {
        get => (string)GetValue(EtiquetaProperty);
        set => SetValue(EtiquetaProperty, value);
    }

    public string Valor
    {
        get => (string)GetValue(ValorProperty);
        set => SetValue(ValorProperty, value);
    }

    public string? Detalle
    {
        get => (string?)GetValue(DetalleProperty);
        set => SetValue(DetalleProperty, value);
    }

    public SymbolRegular Icono
    {
        get => (SymbolRegular)GetValue(IconoProperty);
        set => SetValue(IconoProperty, value);
    }

    public Tono Tono
    {
        get => (Tono)GetValue(TonoProperty);
        set => SetValue(TonoProperty, value);
    }

    public Brush? ColorValor
    {
        get => (Brush?)GetValue(ColorValorProperty);
        set => SetValue(ColorValorProperty, value);
    }

    public Brush? ColorDetalle
    {
        get => (Brush?)GetValue(ColorDetalleProperty);
        set => SetValue(ColorDetalleProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        if (Command is not null)
        {
            Tarjeta.SetResourceReference(System.Windows.Controls.Control.BorderBrushProperty, "BrochaMarca");
        }
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        Tarjeta.ClearValue(System.Windows.Controls.Control.BorderBrushProperty);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (Command?.CanExecute(null) == true)
        {
            Command.Execute(null);
        }
    }

    private static DependencyProperty Registrar<T>(string nombre, T porDefecto) =>
        DependencyProperty.Register(
            nombre,
            typeof(T),
            typeof(TarjetaIndicador),
            new PropertyMetadata(porDefecto, (d, _) => ((TarjetaIndicador)d).Actualizar()));

    private void Actualizar()
    {
        if (FondoIcono is null)
        {
            return;
        }

        Tonos.Pintar(FondoIcono, SimboloIcono, Tono);
        TextoValor.Foreground = ColorValor ?? (Brush)FindResource("BrochaTextoTitulo");
        TextoDetalle.Foreground = ColorDetalle ?? (Brush)FindResource("TextFillColorSecondaryBrush");
        TextoDetalle.Visibility = string.IsNullOrEmpty(Detalle) ? Visibility.Collapsed : Visibility.Visible;
        Cursor = Command is null ? null : Cursors.Hand;
    }
}
