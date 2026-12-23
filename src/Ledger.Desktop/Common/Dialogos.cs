using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Wpf.Ui.Controls;
using MessageBox = Wpf.Ui.Controls.MessageBox;
using MessageBoxResult = Wpf.Ui.Controls.MessageBoxResult;
using TextBlock = System.Windows.Controls.TextBlock;
using PasswordBox = Wpf.Ui.Controls.PasswordBox;
using TextBox = Wpf.Ui.Controls.TextBox;

namespace Ledger.Desktop.Common;

public interface IDialogos
{
    string? ElegirImagen();

    Task<bool> ConfirmarAsync(string titulo, string mensaje, string textoAceptar);

    Task AvisarAsync(string titulo, string mensaje);

    // Devuelve el texto escrito, o null si se canceló.
    Task<string?> PedirTextoAsync(string titulo, string mensaje, string textoAceptar);

    Task<string?> PedirContrasenaAsync(string titulo, string mensaje, string textoAceptar);

    string? ElegirCarpeta(string titulo);

    string? ElegirRespaldo();

    // Si ya hay un archivo con ese nombre, Windows pregunta antes de reemplazarlo.
    string? ElegirDondeGuardar(string titulo, string nombreSugerido, string filtro);
}

public sealed class Dialogos : IDialogos
{
    private const double AnchoDelCampo = 380;

    public string? ElegirImagen()
    {
        var dialogo = new OpenFileDialog
        {
            Title = "Elegir imagen",
            Filter = "Imágenes|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff|Todos los archivos|*.*",
        };
        return dialogo.ShowDialog() == true ? dialogo.FileName : null;
    }

    public async Task<bool> ConfirmarAsync(string titulo, string mensaje, string textoAceptar)
    {
        var caja = new MessageBox
        {
            Title = titulo,
            Content = mensaje,
            PrimaryButtonText = textoAceptar,
            CloseButtonText = "Cancelar",
        };
        return await caja.ShowDialogAsync() == MessageBoxResult.Primary;
    }

    public async Task AvisarAsync(string titulo, string mensaje)
    {
        var caja = new MessageBox { Title = titulo, Content = mensaje, CloseButtonText = "Aceptar" };
        await caja.ShowDialogAsync();
    }

    public async Task<string?> PedirTextoAsync(string titulo, string mensaje, string textoAceptar)
    {
        var campo = new TextBox { Width = AnchoDelCampo, Margin = new Thickness(0, 12, 0, 0) };
        var contenido = new StackPanel();
        contenido.Children.Add(new TextBlock { Text = mensaje, TextWrapping = TextWrapping.Wrap, Width = AnchoDelCampo });
        contenido.Children.Add(campo);
        var caja = new MessageBox
        {
            Title = titulo,
            Content = contenido,
            PrimaryButtonText = textoAceptar,
            CloseButtonText = "Cancelar",
        };
        caja.Loaded += (_, _) => campo.Focus();
        return await caja.ShowDialogAsync() == MessageBoxResult.Primary ? campo.Text : null;
    }

    public async Task<string?> PedirContrasenaAsync(string titulo, string mensaje, string textoAceptar)
    {
        var campo = new PasswordBox { Width = AnchoDelCampo, Margin = new Thickness(0, 12, 0, 0) };
        var contenido = new StackPanel();
        contenido.Children.Add(new TextBlock { Text = mensaje, TextWrapping = TextWrapping.Wrap, Width = AnchoDelCampo });
        contenido.Children.Add(campo);
        var caja = new MessageBox
        {
            Title = titulo,
            Content = contenido,
            PrimaryButtonText = textoAceptar,
            CloseButtonText = "Cancelar",
        };
        caja.Loaded += (_, _) => campo.Focus();
        return await caja.ShowDialogAsync() == MessageBoxResult.Primary ? campo.Password : null;
    }

    public string? ElegirCarpeta(string titulo)
    {
        var dialogo = new OpenFolderDialog { Title = titulo };
        return dialogo.ShowDialog() == true ? dialogo.FolderName : null;
    }

    public string? ElegirRespaldo()
    {
        var dialogo = new OpenFileDialog
        {
            Title = "Elegir respaldo de Ledger",
            Filter = "Respaldos de Ledger|*.zip",
        };
        return dialogo.ShowDialog() == true ? dialogo.FileName : null;
    }

    public string? ElegirDondeGuardar(string titulo, string nombreSugerido, string filtro)
    {
        var dialogo = new SaveFileDialog
        {
            Title = titulo,
            FileName = nombreSugerido,
            DefaultExt = Path.GetExtension(nombreSugerido),
            Filter = filtro,
        };
        return dialogo.ShowDialog() == true ? dialogo.FileName : null;
    }
}
