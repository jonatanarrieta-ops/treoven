namespace Ledger.Application.Configuracion;

// Solo sirve para proponer categorías en el primer uso; no se guarda.
public enum TipoDeTienda
{
    Ropa = 1,
    Calzado = 2,
    RopaYCalzado = 3,
    General = 4,
}

public static class CategoriasIniciales
{
    public static IReadOnlyList<string> De(TipoDeTienda tipo) => tipo switch
    {
        TipoDeTienda.Ropa =>
            ["Camisetas", "Suéteres", "Jeans", "Bermudas", "Vestidos", "Ropa interior", "Gorras", "Accesorios"],
        TipoDeTienda.Calzado => ["Tenis", "Zapatos", "Sandalias", "Botas", "Medias"],
        TipoDeTienda.RopaYCalzado =>
        [
            "Camisetas", "Suéteres", "Jeans", "Bermudas", "Tenis", "Zapatos", "Sandalias", "Gorras", "Gafas",
            "Accesorios",
        ],
        TipoDeTienda.General => ["Alimentos", "Bebidas", "Aseo", "Papelería", "Varios"],
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Tipo de tienda desconocido."),
    };
}
