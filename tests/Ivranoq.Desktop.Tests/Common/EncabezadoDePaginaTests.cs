using System.Windows;
using System.Windows.Controls;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Tests.Dobles;

namespace Ivranoq.Desktop.Tests.Common;

[Collection(nameof(AplicacionDePrueba))]
public class EncabezadoDePaginaTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void Encabezado_SinEspacio_RecortaElSubtituloAntesDeLasAcciones() => aplicacion.Ejecutar(() =>
    {
        var boton = new Button { Width = 200, Content = "Nuevo" };
        var encabezado = new EncabezadoDePagina
        {
            Titulo = "Productos",
            Subtitulo = "Un subtítulo bastante más largo de lo que cabe al lado del botón",
            Acciones = boton,
        };
        var ventana = new Window { Content = encabezado, Width = 420, Height = 200 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            var subtitulo = (TextBlock)encabezado.FindName("TextoSubtitulo");
            double finDelTexto = subtitulo.TranslatePoint(new Point(subtitulo.ActualWidth, 0), encabezado).X;

            subtitulo.TextTrimming.ShouldBe(TextTrimming.CharacterEllipsis);
            boton.ActualWidth.ShouldBe(200);
            finDelTexto.ShouldBeLessThanOrEqualTo(boton.TranslatePoint(default, encabezado).X);
        }
        finally
        {
            ventana.Close();
        }
    });
}
