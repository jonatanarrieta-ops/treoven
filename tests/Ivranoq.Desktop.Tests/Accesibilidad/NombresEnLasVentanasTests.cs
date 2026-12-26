using System.Globalization;
using System.Windows;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Tests.Dobles;
using static Ivranoq.Desktop.Tests.Dobles.ArbolVisual;
using Button = System.Windows.Controls.Button;
using PasswordBox = Wpf.Ui.Controls.PasswordBox;
using TextBox = Wpf.Ui.Controls.TextBox;

namespace Ivranoq.Desktop.Tests.Accesibilidad;

[Collection(nameof(AplicacionDePrueba))]
public sealed class NombresEnLasVentanasTests(AplicacionDePrueba aplicacion)
{
    public static TheoryData<Type> Todas => VentanasDelPrograma.Todas;

    [Theory]
    [MemberData(nameof(Todas))]
    public void NingunControl_DiceElNombreDeUnaClase(Type tipo) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var (ventana, cambios) = VentanasDelPrograma.Crear(tipo);
        Revisar(ventana, cambios);
    });

    [Fact]
    public void LosDialogosConUnCampo_DicenQueSePide() => aplicacion.Ejecutar(() =>
    {
        var texto = new TextBox();
        Revisar(
            Dialogos.CrearConCampo("Nueva categoría", "Escriba el nombre de la categoría.", "Crear", texto),
            () => Escribir(texto, () => texto.Text = "Bebidas"));

        var contrasena = new PasswordBox();
        Revisar(
            Dialogos.CrearConCampo("Confirme con su contraseña", "Por seguridad, escríbala.", "Restaurar", contrasena),
            () => Escribir(contrasena, () => contrasena.Password = "Nueva-1234"));
    });

    // El botón de borrar solo aparece con el foco en el campo y algo escrito.
    private static void Escribir(TextBox campo, Action escribir)
    {
        campo.Focus().ShouldBeTrue();
        escribir();
        AplicacionDePrueba.Esperar();
        Descendientes<Button>(campo).Single(b => b.Name == "ClearButton").IsVisible.ShouldBeTrue();
    }

    private static void Revisar(Window ventana, params Action[] cambios)
    {
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            NombresParaElLector.Revisar(ventana, cambios);
        }
        finally
        {
            ventana.Close();
            AplicacionDePrueba.Esperar();
        }
    }
}
