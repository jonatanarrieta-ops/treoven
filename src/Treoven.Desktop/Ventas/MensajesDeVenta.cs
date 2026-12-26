using Treoven.Desktop.Common;

namespace Treoven.Desktop.Ventas;

public static class MensajesDeVenta
{
    public const string SinCliente = "Cliente de mostrador";

    public const string FechaNoEntendida =
        "La fecha en que queda de pagar" + FechasEnTexto.NoSeEntendio + ", elíjala en el calendario o déjela vacía.";

    public const string EspereAQueSeGuarde = "Espere a que se guarde la venta.";

    public const string ComisionNoEntendida = "Escriba el porcentaje de la comisión, por ejemplo 10 o 7,5.";
}
