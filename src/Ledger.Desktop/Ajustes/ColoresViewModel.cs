using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tema;
using Ledger.Domain.Configuracion;

namespace Ledger.Desktop.Ajustes;

public sealed record OpcionDePaleta(Paleta Paleta, string Nombre, Brush Muestra, bool EsActual);

public sealed partial class ColoresViewModel : ObservableObject, ISeccionDeAjustes
{
    private readonly MarcaDelNegocio _marca;

    public ColoresViewModel(MarcaDelNegocio marca)
    {
        _marca = marca;
        Opciones = [.. Paletas.Todas.Select(p => new OpcionDePaleta(p.Paleta, p.Nombre, Muestra(p), p.Paleta == marca.Paleta))];
    }

    public ObservableCollection<OpcionDePaleta> Opciones { get; }

    public Aviso Aviso { get; } = new();

    public Task CargarAsync()
    {
        Aviso.Ocultar();
        MarcarActual();
        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task ElegirAsync(OpcionDePaleta opcion)
    {
        var resultado = await _marca.CambiarPaletaAsync(opcion.Paleta);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        MarcarActual();
        Aviso.MostrarExito("Colores cambiados.");
    }

    // Se cambian solo las fichas que lo necesitan: rehacer la lista le quitaría el foco del teclado a la elegida.
    private void MarcarActual()
    {
        for (int i = 0; i < Opciones.Count; i++)
        {
            bool esActual = Opciones[i].Paleta == _marca.Paleta;
            if (Opciones[i].EsActual != esActual)
            {
                Opciones[i] = Opciones[i] with { EsActual = esActual };
            }
        }
    }

    private static SolidColorBrush Muestra(ColoresDePaleta colores)
    {
        var brocha = new SolidColorBrush(colores.Principal);
        brocha.Freeze();
        return brocha;
    }
}
