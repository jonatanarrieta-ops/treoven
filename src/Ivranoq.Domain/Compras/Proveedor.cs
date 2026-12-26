using Ivranoq.Domain.Common;

namespace Ivranoq.Domain.Compras;

public sealed class Proveedor : Entidad
{
    public const int LongitudMaximaNombre = 120;
    public const int LongitudMaximaContacto = 120;

    private Proveedor()
    {
        Nombre = string.Empty;
        NombreBusqueda = string.Empty;
    }

    public string Nombre { get; private set; }

    public string NombreBusqueda { get; private set; }

    public string? Contacto { get; private set; }

    public static Resultado<Proveedor> Crear(string? nombre, string? contacto)
    {
        var proveedor = new Proveedor();
        var resultado = proveedor.Actualizar(nombre, contacto);
        return resultado.EsExitoso ? Resultado.Exito(proveedor) : Resultado.Fallo<Proveedor>(resultado.Error!);
    }

    public Resultado Actualizar(string? nombre, string? contacto)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return Resultado.Fallo("Escriba el nombre del proveedor.");
        }

        if (nombre.Trim().Length > LongitudMaximaNombre)
        {
            return Resultado.Fallo($"El nombre del proveedor no puede tener más de {LongitudMaximaNombre} caracteres.");
        }

        if (contacto?.Trim().Length > LongitudMaximaContacto)
        {
            return Resultado.Fallo($"El contacto no puede tener más de {LongitudMaximaContacto} caracteres.");
        }

        Nombre = nombre.Trim();
        NombreBusqueda = TextoDeBusqueda.Normalizar(Nombre);
        Contacto = string.IsNullOrWhiteSpace(contacto) ? null : contacto.Trim();
        return Resultado.Exito();
    }
}
