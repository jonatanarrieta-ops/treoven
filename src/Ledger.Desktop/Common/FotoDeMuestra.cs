namespace Ledger.Desktop.Common;

// La foto de uno de los productos de una venta o de una compra.
public sealed record FotoDeMuestra(string Nombre, string? RutaMiniatura)
{
    // Es lo que lee un lector de pantalla.
    public override string ToString() => Nombre;
}
