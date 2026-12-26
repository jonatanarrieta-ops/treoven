using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Caja;

public sealed partial class Denominacion(int valor, bool esBillete) : ObservableObject
{
    // Es el tope para que un código de barras leído aquí por error no pase por una cantidad.
    private const int CantidadMaxima = 99_999;

    // También cuenta los ceros de adelante. De 012345678905 la casilla deja 012345, que no es una cantidad.
    private const int CifrasMaximas = 5;

    private const string SinSubtotal = "–";

    public int Valor { get; } = valor;

    public string Rotulo { get; } = FormatoMoneda.ParaEditar(valor);

    public string Nombre { get; } = FormatoMoneda.SinPartir(
        $"{(esBillete ? "Billetes" : "Monedas")} de {FormatoMoneda.Formatear(valor)}");

    public string NombreDeMenos { get; } = $"Quitar {Uno(valor, esBillete)}";

    public string NombreDeMas { get; } = $"Poner {Uno(valor, esBillete)}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Subtotal), nameof(TextoDelSubtotal), nameof(HayAlguno), nameof(SeEntiende))]
    public partial string Cantidad { get; set; } = string.Empty;

    public bool EstaVacia => string.IsNullOrWhiteSpace(Cantidad);

    public bool SeEntiende => Unidades is not null;

    public decimal Subtotal => (decimal)Valor * (Unidades ?? 0);

    public bool HayAlguno => Unidades > 0;

    public string TextoDelSubtotal =>
        !SeEntiende ? "Revise" : HayAlguno ? FormatoMoneda.Formatear(Subtotal) : SinSubtotal;

    public string CantidadMalEscrita =>
        $"{Nombre}: escriba la cantidad con un número entero y sin puntos, hasta {CantidadMaxima}.";

    private int? Unidades =>
        EstaVacia ? 0
        : Cantidad.Trim().Length > CifrasMaximas ? null
        : int.TryParse(
            Cantidad, NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.CurrentCulture, out int unidades)
            ? unidades
        : null;

    [RelayCommand]
    private void Mas() => Cambiar(1);

    [RelayCommand]
    private void Menos() => Cambiar(-1);

    private void Cambiar(int paso)
    {
        if (Unidades + paso is >= 0 and <= CantidadMaxima and int cantidad)
        {
            Cantidad = cantidad.ToString(CultureInfo.CurrentCulture);
        }
    }

    private static string Uno(int valor, bool esBillete) =>
        FormatoMoneda.SinPartir($"{(esBillete ? "un billete" : "una moneda")} de {FormatoMoneda.Formatear(valor)}");
}
