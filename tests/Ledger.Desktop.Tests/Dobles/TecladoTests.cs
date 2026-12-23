using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Ledger.Desktop.Tests.Dobles;

// WPF recuerda la última tecla presionada aunque cambie la ventana: si nadie la suelta, la siguiente prueba la recibe repetida.
[Collection(nameof(AplicacionDePrueba))]
public sealed class TecladoTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void Presionar_DosVeces_NingunaEsRepetida() => ConUnCampo((_, repetidas) =>
    {
        Teclado.Presionar(Key.F12);
        Teclado.Presionar(Key.F12);

        repetidas.ShouldBe([false, false]);
    });

    // La prueba anterior termina con la tecla que cierra su ventana.
    [Fact]
    public void Presionar_LaQueCerroOtraVentana_NoEsRepetida()
    {
        ConUnCampo((ventana, _) =>
        {
            ventana.PreviewKeyDown += (_, _) => ventana.Close();
            Teclado.Presionar(Key.Escape);
            ventana.IsVisible.ShouldBeFalse();
        });

        ConUnCampo((_, repetidas) =>
        {
            Teclado.Presionar(Key.Escape);

            repetidas.ShouldBe([false]);
        });
    }

    [Fact]
    public void Presionar_SiLaPaginaFalla_TambienLaSuelta() => ConUnCampo((ventana, repetidas) =>
    {
        KeyEventHandler fallar = (_, _) => throw new InvalidOperationException("falla al presionar");
        ventana.PreviewKeyDown += fallar;
        Should.Throw<InvalidOperationException>(() => Teclado.Presionar(Key.F12)).Message.ShouldBe("falla al presionar");
        ventana.PreviewKeyDown -= fallar;

        Teclado.Presionar(Key.F12);

        repetidas.ShouldBe([false, false]);
    });

    [Fact]
    public void Sostener_LaRepite_HastaQueSeSuelta() => ConUnCampo((_, repetidas) =>
    {
        Teclado.Sostener(Key.F12);
        Teclado.Sostener(Key.F12);
        Teclado.Soltar(Key.F12);
        Teclado.Presionar(Key.F12);

        repetidas.ShouldBe([false, true, false]);
    });

    // Repetidas: si cada tecla que llegó a la ventana venía de una que seguía presionada.
    private void ConUnCampo(Action<Window, List<bool>> prueba) => aplicacion.Ejecutar(() =>
    {
        var campo = new TextBox();
        var ventana = new Window { Style = null, Content = campo, Width = 300, Height = 200 };
        var repetidas = new List<bool>();
        ventana.PreviewKeyDown += (_, e) => repetidas.Add(e.IsRepeat);
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            campo.Focus().ShouldBeTrue();
            prueba(ventana, repetidas);
        }
        finally
        {
            ventana.Close();
        }
    });
}
