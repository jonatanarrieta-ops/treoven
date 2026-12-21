namespace Ledger.Infrastructure.Persistencia.Configuraciones;

// Id fijos de los datos iniciales de cada lista. Se declaran una sola vez: las pruebas y el código los toman de aquí.
public static class CatalogosIniciales
{
    public static readonly Guid Efectivo = new("019b4000-0000-7000-8000-000000000001");
    public static readonly Guid Nequi = new("019b4000-0000-7000-8000-000000000002");
    public static readonly Guid Daviplata = new("019b4000-0000-7000-8000-000000000003");
    public static readonly Guid Transferencia = new("019b4000-0000-7000-8000-000000000004");
    public static readonly Guid Tarjeta = new("019b4000-0000-7000-8000-000000000005");

    public static readonly Guid Tienda = new("019b4000-0000-7000-8000-000000000011");
    public static readonly Guid WhatsApp = new("019b4000-0000-7000-8000-000000000012");
    public static readonly Guid RedesSociales = new("019b4000-0000-7000-8000-000000000013");
}
