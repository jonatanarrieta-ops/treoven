using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Caja;

// Un billete o una moneda del cajón y cuántos hay de ese valor.
public sealed partial class Denominacion(int valor, bool esBillete) : ObservableObject
{
    // Muy por encima de lo que cabe en un cajón: un código de barras leído aquí por error no pasa por una cantidad.
    private const int CantidadMaxima = 99_999;

    // Se cuentan también los ceros de adelante: la casilla recorta un código como 012345678905, y lo que queda no es una cantidad.
    private const int CifrasMaximas = 5;

    private const string SinSubtotal = "–";

    public int Valor { get; } = valor;

    // "50.000", como va escrito en el billete.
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

    // Vacía es cero; nula si lo escrito no es una cantidad.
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
