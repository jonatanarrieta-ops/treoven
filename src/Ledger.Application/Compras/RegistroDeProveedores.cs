using Ledger.Domain.Common;
using Ledger.Domain.Compras;

namespace Ledger.Application.Compras;

// Compras y gastos usan los mismos proveedores: "surtimax", "Surtimax" y "SURTIMAX " son el mismo.
public static class RegistroDeProveedores
{
    // Si ya existe y se escribe un contacto, se actualiza.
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
