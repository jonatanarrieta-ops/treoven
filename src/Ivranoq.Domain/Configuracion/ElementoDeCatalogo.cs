using Ivranoq.Domain.Common;

namespace Ivranoq.Domain.Configuracion;

// Un elemento en uso no se borra, solo se desactiva (RF-CFG-02).
public abstract class ElementoDeCatalogo : Entidad
{
    public const int LongitudMaximaNombre = 60;

    protected ElementoDeCatalogo(string nombre, int orden)
    {
        Nombre = NormalizarNombre(nombre);
        Orden = orden;
        Activo = true;
    }

    public string Nombre { get; private set; }

    public bool Activo { get; private set; }

    public int Orden { get; private set; }

    public static Resultado ValidarNombre(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return Resultado.Fallo("Escriba el nombre.");
        }

        return nombre.Trim().Length > LongitudMaximaNombre
            ? Resultado.Fallo($"El nombre no puede tener más de {LongitudMaximaNombre} caracteres.")
            : Resultado.Exito();
    }

    public void Renombrar(string nombre) => Nombre = NormalizarNombre(nombre);

    public void CambiarOrden(int orden) => Orden = orden;

    public void Activar() => Activo = true;

    public void Desactivar() => Activo = false;

    private static string NormalizarNombre(string nombre)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);
        string limpio = nombre.Trim();
        if (limpio.Length > LongitudMaximaNombre)
        {
            throw new ArgumentException(
                $"El nombre no puede tener más de {LongitudMaximaNombre} caracteres.", nameof(nombre));
        }

        return limpio;
    }
}
