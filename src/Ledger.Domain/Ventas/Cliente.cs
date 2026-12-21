using Ledger.Domain.Common;

namespace Ledger.Domain.Ventas;

public sealed class Cliente : Entidad
{
    public const int LongitudMaximaNombre = 120;
    public const int LongitudMaximaContacto = 120;

    private Cliente()
    {
        Nombre = string.Empty;
        NombreBusqueda = string.Empty;
    }

    public string Nombre { get; private set; }

    // Dos clientes no pueden llamarse igual sin importar tildes ni mayúsculas (RF-CRE-06).
    public string NombreBusqueda { get; private set; }

    public string? Contacto { get; private set; }

    public DateTime FechaCreacion { get; private set; }

    public static Resultado<Cliente> Crear(string? nombre, string? contacto, DateTime fecha)
    {
        var cliente = new Cliente { FechaCreacion = fecha };
        var resultado = cliente.Actualizar(nombre, contacto);
        return resultado.EsExitoso ? Resultado.Exito(cliente) : Resultado.Fallo<Cliente>(resultado.Error!);
    }

    public Resultado Actualizar(string? nombre, string? contacto)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return Resultado.Fallo("Escriba el nombre del cliente.");
        }

        if (nombre.Trim().Length > LongitudMaximaNombre)
        {
            return Resultado.Fallo($"El nombre del cliente no puede tener más de {LongitudMaximaNombre} caracteres.");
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
