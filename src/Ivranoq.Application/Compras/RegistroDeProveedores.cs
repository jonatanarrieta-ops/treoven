using Ivranoq.Domain.Common;
using Ivranoq.Domain.Compras;

namespace Ivranoq.Application.Compras;

public static class RegistroDeProveedores
{
    public static Resultado<Proveedor> ObtenerOCrear(Proveedor? existente, string? nombre, string? contacto)
    {
        if (existente is null)
        {
            return Proveedor.Crear(nombre, contacto);
        }

        if (!string.IsNullOrWhiteSpace(contacto))
        {
            var actualizacion = existente.Actualizar(existente.Nombre, contacto);
            if (!actualizacion.EsExitoso)
            {
                return Resultado.Fallo<Proveedor>(actualizacion.Error!);
            }
        }

        return Resultado.Exito(existente);
    }
}
