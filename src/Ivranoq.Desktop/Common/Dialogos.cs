using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Microsoft.Win32;
using MessageBox = Wpf.Ui.Controls.MessageBox;
using MessageBoxResult = Wpf.Ui.Controls.MessageBoxResult;
using PasswordBox = Wpf.Ui.Controls.PasswordBox;
using TextBlock = System.Windows.Controls.TextBlock;
using TextBox = Wpf.Ui.Controls.TextBox;

namespace Ivranoq.Desktop.Common;

public interface IDialogos
{
    string? ElegirImagen();

    Task<bool> ConfirmarAsync(
        string titulo, string mensaje, string textoAceptar, string textoCancelar = "Cancelar", bool conSonido = false);

    Task AvisarAsync(string titulo, string mensaje);

    Task<string?> PedirTextoAsync(string titulo, string mensaje, string textoAceptar);

    Task<string?> PedirContrasenaAsync(string titulo, string mensaje, string textoAceptar);

    string? ElegirCarpeta(string titulo);

    string? ElegirRespaldo();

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

    public async Task<bool> ConfirmarAsync(
        string titulo, string mensaje, string textoAceptar, string textoCancelar = "Cancelar", bool conSonido = false)
    {
        var caja = new MessageBox
        {
            Title = titulo,
            Content = mensaje,
            PrimaryButtonText = textoAceptar,
            CloseButtonText = textoCancelar,
        };
        if (conSonido)
        {
            // El de "Pregunta" viene vacío en Windows 10 y 11.
            SystemSounds.Exclamation.Play();
        }

        return await caja.ShowDialogAsync() == MessageBoxResult.Primary;
    }

    public async Task AvisarAsync(string titulo, string mensaje)
    {
        var caja = new MessageBox { Title = titulo, Content = mensaje, CloseButtonText = "Aceptar" };
        await caja.ShowDialogAsync();
    }

    public async Task<string?> PedirTextoAsync(string titulo, string mensaje, string textoAceptar)
    {
        var campo = new TextBox();
        var caja = CrearConCampo(titulo, mensaje, textoAceptar, campo);
        return await caja.ShowDialogAsync() == MessageBoxResult.Primary ? campo.Text : null;
    }

    public async Task<string?> PedirContrasenaAsync(string titulo, string mensaje, string textoAceptar)
    {
        var campo = new PasswordBox();
        var caja = CrearConCampo(titulo, mensaje, textoAceptar, campo);
        return await caja.ShowDialogAsync() == MessageBoxResult.Primary ? campo.Password : null;
    }

    public static MessageBox CrearConCampo(string titulo, string mensaje, string textoAceptar, Control campo)
    {
        ArgumentNullException.ThrowIfNull(campo);

        AutomationProperties.SetName(campo, titulo);
        AutomationProperties.SetHelpText(campo, mensaje);
        campo.Width = AnchoDelCampo;
        campo.Margin = new Thickness(0, 12, 0, 0);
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
        return caja;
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
            Title = "Elegir respaldo de Ivranoq",
            Filter = "Respaldos de Ivranoq|*.zip",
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
