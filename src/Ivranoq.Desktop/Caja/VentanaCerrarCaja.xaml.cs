using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Ivranoq.Application.Caja;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Caja;

public partial class VentanaCerrarCaja
{
    private const double AnchoCompleto = 1010;
    private const double AltoCompleto = 618;
    private const double AireALosLados = 24;
    private const double AireArribaYAbajo = 48;
    private const double LadoEstrecho = 262;

    private readonly CerrarCajaViewModel _viewModel;

    public VentanaCerrarCaja(CerrarCajaViewModel viewModel, IDialogos dialogos)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        CursorEnCampo.SeleccionarAlLlegarConTab(this);
        viewModel.CampoPorEnfocar += (_, campo) => Enfocar(campo);
        viewModel.Cerrada += (_, _) => Close();
        Loaded += (_, _) => Cajon.Enfocar();

        Closing += (_, e) => e.Cancel = viewModel.Cerrando;
        ConfirmacionDeCierre.Activar(
            this,
            () => viewModel.AdvertenciaAlCerrar is not null,
            () => dialogos.ConfirmarAsync("Salir sin cerrar", viewModel.AdvertenciaAlCerrar!, "Salir"));
    }

    public bool Mostrar(DiaDeCaja caja, EstadoDeCaja estado)
    {
        _viewModel.Mostrar(caja, estado);
        Owner = System.Windows.Application.Current.MainWindow;
        AjustarA(Owner.RenderSize);
        ShowDialog();
        return _viewModel.SeCerro;
    }

    public void AjustarA(Size programa)
    {
        Width = Math.Min(AnchoCompleto, programa.Width - AireALosLados);
        Height = Math.Min(AltoCompleto, programa.Height - AireArribaYAbajo);
        if (Width < AnchoCompleto)
        {
            Lado.Width = new GridLength(LadoEstrecho);
        }
    }

    // Quien cuenta escribe y da Enter, y eso no debe cerrar la caja a medio contar.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled || e.Key != Key.Enter)
        {
            return;
        }

        if (e.IsRepeat)
        {
            e.Handled = true;
        }
        else if (Keyboard.FocusedElement is TextBox campo)
        {
            e.Handled = true;
            campo.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            (Keyboard.FocusedElement as TextBox)?.SelectAll();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && e is { Key: Key.Escape, IsRepeat: false })
        {
            e.Handled = true;
            Close();
        }
    }

    private void Enfocar(CampoDeCierre campo)
    {
        if (campo == CampoDeCierre.Casillas)
        {
            Cajon.Enfocar();
            return;
        }

        CursorEnCampo.Llevar(campo == CampoDeCierre.Total ? Total : Nota);
    }

    private void AlCancelar(object sender, RoutedEventArgs e) => Close();
}
