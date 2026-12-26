using System.Windows;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Gastos;

public partial class GastosPage
{
    private const double AnchoParaDosColumnas = 940;

    public static readonly DependencyProperty ApiladosProperty = DependencyProperty.Register(
        nameof(Apilados), typeof(bool), typeof(GastosPage), new PropertyMetadata(false));

    private readonly GastosViewModel _viewModel;

    public GastosPage(GastosViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        TeclaDeBusqueda.Conectar(this, Buscador);
        VolverALaPagina.Conectar(this, () =>
        {
            viewModel.Formulario.ProponerLaFechaDeHoy();
            return Task.CompletedTask;
        });
        SizeChanged += (_, e) => Apilados = e.NewSize.Width < AnchoParaDosColumnas;
        viewModel.Filtrados += (_, _) => VolverArriba();
        Loaded += async (_, _) =>
        {
            await viewModel.CargarAsync();
            if (IsLoaded && viewModel.VieneARegistrar)
            {
                Formulario.Enfocar(CampoDeGasto.Concepto);
            }
        };
    }

    public bool Apilados
    {
        get => (bool)GetValue(ApiladosProperty);
        set => SetValue(ApiladosProperty, value);
    }

    private void VolverArriba()
    {
        if (_viewModel.Fijos.Count > 0)
        {
            Fijos.TraerALaVista(0);
        }

        if (_viewModel.Variables.Count > 0)
        {
            Variables.TraerALaVista(0);
        }
    }
}
