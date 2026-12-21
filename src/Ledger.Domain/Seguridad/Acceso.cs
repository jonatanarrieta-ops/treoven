using Ledger.Domain.Common;

namespace Ledger.Domain.Seguridad;

public sealed class Acceso : Entidad
{
    // Hay un solo acceso por base: su Id es fijo y la base no admite otro.
    public static readonly Guid IdUnico = new("019b4000-0000-7000-8000-000000000101");

    public Acceso(SecretoProtegido contrasena, SecretoProtegido codigoRecuperacion, DateTime fecha)
        : base(IdUnico)
    {
        ArgumentNullException.ThrowIfNull(contrasena);
        ArgumentNullException.ThrowIfNull(codigoRecuperacion);

        Contrasena = contrasena;
        CodigoRecuperacion = codigoRecuperacion;
        FechaCreacion = fecha;
        FechaUltimoCambio = fecha;
    }

    // Para EF Core: las propiedades compuestas no se pueden pasar por el constructor.
    private Acceso()
    {
        Contrasena = null!;
        CodigoRecuperacion = null!;
    }

    public SecretoProtegido Contrasena { get; private set; }

    public SecretoProtegido CodigoRecuperacion { get; private set; }

    public DateTime FechaCreacion { get; private set; }

    public DateTime FechaUltimoCambio { get; private set; }

    public void CambiarContrasena(SecretoProtegido nueva, DateTime fecha)
    {
        ArgumentNullException.ThrowIfNull(nueva);
        Contrasena = nueva;
        FechaUltimoCambio = fecha;
    }

    public void CambiarCodigoRecuperacion(SecretoProtegido nuevo, DateTime fecha)
    {
        ArgumentNullException.ThrowIfNull(nuevo);
        CodigoRecuperacion = nuevo;
        FechaUltimoCambio = fecha;
    }
}
