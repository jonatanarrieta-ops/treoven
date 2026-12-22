using System.Windows.Controls;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Gastos;

// Su DataContext es un FormularioDeGastoViewModel.
public partial class FormularioDeGasto
{
    private FormularioDeGastoViewModel? _viewModel;

    public FormularioDeGasto()
    {
        InitializeComponent();
        CursorEnCampo.SeleccionarAlLlegarConTab(this);
        DataContextChanged += (_, e) =>
        {
            _viewModel = e.NewValue as FormularioDeGastoViewModel;
            if (_viewModel is not null)
            {
                _viewModel.CampoPorEnfocar += (_, campo) => Enfocar(campo);
            }
        };
    }

    public void Enfocar(CampoDeGasto campo) => CursorEnCampo.Llevar(campo switch
    {
        CampoDeGasto.Concepto => Concepto,
        CampoDeGasto.Valor => Valor,
        CampoDeGasto.Fecha => Fecha,
        CampoDeGasto.Proveedor => Proveedor,
        _ => Guardar,
    });

    private void AlNoEntenderLaFecha(object? sender, DatePickerDateValidationErrorEventArgs e) =>
        _viewModel?.AvisarFechaNoEntendida();
}
