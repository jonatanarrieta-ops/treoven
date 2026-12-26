using System.Windows.Controls;

namespace Ivranoq.Desktop.Ajustes;

public partial class AjustesPage
{
    private readonly AjustesViewModel _viewModel;

    public AjustesPage(AjustesViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        // Se conecta después de cargar la vista porque la lista, al llenarse, ya avisa que quedó elegida la primera.
        Pestanas.SelectionChanged += AlElegirPestana;
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }

    private void AlElegirPestana(object sender, SelectionChangedEventArgs e)
    {
        if (Pestanas.SelectedItem is PestanaDeAjustes pestana)
        {
            _viewModel.ElegirCommand.Execute(pestana);
            Desplazamiento.ScrollToTop();
        }
    }
}
