using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;

namespace Ledger.Domain.Compras;

public sealed record LineaDeCompra(Producto Producto, int Cantidad, Money CostoUnitario);

public sealed class CompraLinea : Entidad
{
    internal CompraLinea(
        Guid presentacionId, int cantidad, Money costoUnitario, Money costoUnitarioFinal, Money costoAnterior, Money costoResultante)
    {
        PresentacionId = presentacionId;
        Cantidad = cantidad;
        CostoUnitario = costoUnitario;
        CostoUnitarioFinal = costoUnitarioFinal;
        CostoAnterior = costoAnterior;
        CostoResultante = costoResultante;
    }

    private CompraLinea()
    {
    }

    public Guid CompraId { get; private set; }

    public Guid PresentacionId { get; private set; }

    public int Cantidad { get; private set; }

    // Lo que se pagó por unidad según el pedido.
    public Money CostoUnitario { get; private set; }

    // Con su parte de los cargos adicionales: es el que entra al precio real del producto.
    public Money CostoUnitarioFinal { get; private set; }

    // Precio real del producto antes y después de esta compra: permiten deshacerla con exactitud al anular.
    public Money CostoAnterior { get; private set; }

    public Money CostoResultante { get; private set; }

    public Money Subtotal => CostoUnitario * Cantidad;
}

public sealed class Compra : Entidad
{
    public const int LongitudMaximaNota = 200;
    public const int LongitudMaximaMotivo = 200;

    private readonly List<CompraLinea> _lineas = [];

    private Compra()
    {
        Proveedor = null!;
    }

    // 0 mientras no se ha guardado.
    public int Numero { get; private set; }

    public Guid ProveedorId { get; private set; }

    public Proveedor Proveedor { get; private set; }

    public DateOnly Fecha { get; private set; }

    public string? Nota { get; private set; }

    // Envío, impuestos u otros cobros del pedido. Se reparten en el precio real de los productos.
    public Money CargosAdicionales { get; private set; }

    public DateTime FechaRegistro { get; private set; }

    public bool Anulada { get; private set; }

    public DateTime? FechaAnulacion { get; private set; }

    public string? MotivoAnulacion { get; private set; }

    public IReadOnlyList<CompraLinea> Lineas => _lineas;

    public Money Subtotal => _lineas.Aggregate(Money.Cero, (total, linea) => total + linea.Subtotal);

    public Money Total => Subtotal + CargosAdicionales;

    // El número que ve la persona usuaria (nunca el Id). Lo da la base al guardar por primera vez:
    // no cambia al editar ni al anular.
    public void AsignarNumero(int numero)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(numero);
        if (Numero != 0)
        {
            throw new InvalidOperationException($"Ya tiene el número {Numero}.");
        }

        Numero = numero;
    }

    public static Resultado<(Compra Compra, IReadOnlyList<MovimientoInventario> Movimientos)> Registrar(
        Proveedor proveedor,
        DateOnly fecha,
        string? nota,
        Money cargosAdicionales,
        IReadOnlyList<LineaDeCompra> lineas,
        DateTime ahora)
    {
        ArgumentNullException.ThrowIfNull(proveedor);
        ArgumentNullException.ThrowIfNull(lineas);

        var validacion = Validar(nota, cargosAdicionales, lineas);
        if (!validacion.EsExitoso)
        {
            return Resultado.Fallo<(Compra, IReadOnlyList<MovimientoInventario>)>(validacion.Error!);
        }

        var compra = new Compra
        {
            Proveedor = proveedor,
            ProveedorId = proveedor.Id,
            Fecha = fecha,
            Nota = string.IsNullOrWhiteSpace(nota) ? null : nota.Trim(),
            CargosAdicionales = cargosAdicionales,
            FechaRegistro = ahora,
        };

        var cargos = RepartirCargos(cargosAdicionales, [.. lineas.Select(l => (l.CostoUnitario * l.Cantidad, l.Cantidad))]);
        var movimientos = new List<MovimientoInventario>(lineas.Count);
        for (int i = 0; i < lineas.Count; i++)
        {
            var linea = lineas[i];
            var costoFinal = linea.CostoUnitario + Money.De(cargos[i].Valor / linea.Cantidad);
            var costoAnterior = linea.Producto.Costo;
            movimientos.Add(linea.Producto.RegistrarEntradaDeCompra(linea.Cantidad, costoFinal, compra, ahora));
            compra._lineas.Add(new CompraLinea(
                linea.Producto.PresentacionUnica.Id, linea.Cantidad, linea.CostoUnitario, costoFinal, costoAnterior, linea.Producto.Costo));
        }

        return Resultado.Exito<(Compra, IReadOnlyList<MovimientoInventario>)>((compra, movimientos));
    }

    // Saca del stock lo que entró con la compra. Si alguna parte ya se vendió o ajustó, no se anula nada.
    public Resultado<IReadOnlyList<MovimientoInventario>> Anular(
        string? motivo, IReadOnlyDictionary<Guid, Producto> productosPorPresentacion, DateTime ahora)
    {
        ArgumentNullException.ThrowIfNull(productosPorPresentacion);

        if (Anulada)
        {
            return Resultado.Fallo<IReadOnlyList<MovimientoInventario>>("La compra ya está anulada.");
        }

        if (string.IsNullOrWhiteSpace(motivo))
        {
            return Resultado.Fallo<IReadOnlyList<MovimientoInventario>>("Escriba el motivo de la anulación.");
        }

        if (motivo.Trim().Length > LongitudMaximaMotivo)
        {
            return Resultado.Fallo<IReadOnlyList<MovimientoInventario>>(
                $"El motivo no puede tener más de {LongitudMaximaMotivo} caracteres.");
        }

        foreach (var linea in _lineas)
        {
            var producto = productosPorPresentacion[linea.PresentacionId];
            if (!producto.PuedeRevertirCompra(linea))
            {
                return Resultado.Fallo<IReadOnlyList<MovimientoInventario>>(
                    $"No se puede anular: de \"{producto.Nombre}\" entraron {linea.Cantidad} y solo quedan " +
                    $"{producto.UnidadesDe(linea.PresentacionId)} (el resto ya se vendió o se ajustó).");
            }
        }

        string motivoLimpio = motivo.Trim();
        var movimientos = _lineas
            .Select(l => productosPorPresentacion[l.PresentacionId].RevertirEntradaDeCompra(
                l, this, ahora, $"Compra anulada: {motivoLimpio}"))
            .ToList();

        Anulada = true;
        FechaAnulacion = ahora;
        MotivoAnulacion = motivoLimpio;
        return Resultado.Exito<IReadOnlyList<MovimientoInventario>>(movimientos);
    }

    // Reparte los cargos en proporción al valor de cada línea (si todo vale cero, según las unidades).
    // La última línea recibe lo que sobre del redondeo, para que la suma sea exacta.
    public static IReadOnlyList<Money> RepartirCargos(Money cargos, IReadOnlyList<(Money Valor, int Unidades)> lineas)
    {
        ArgumentNullException.ThrowIfNull(lineas);
        if (lineas.Count == 0)
        {
            return [];
        }

        decimal totalValor = lineas.Sum(l => l.Valor.Valor);
        decimal divisor = totalValor > 0 ? totalValor : lineas.Sum(l => l.Unidades);
        var reparto = new Money[lineas.Count];
        var asignado = Money.Cero;
        for (int i = 0; i < lineas.Count - 1; i++)
        {
            decimal peso = totalValor > 0 ? lineas[i].Valor.Valor : lineas[i].Unidades;
            reparto[i] = Money.De(cargos.Valor * peso / divisor);
            asignado += reparto[i];
        }

        reparto[^1] = cargos - asignado;
        return reparto;
    }

    private static Resultado Validar(string? nota, Money cargosAdicionales, IReadOnlyList<LineaDeCompra> lineas)
    {
        if (lineas.Count == 0)
        {
            return Resultado.Fallo("Agregue al menos un producto a la compra.");
        }

        var repetido = lineas.GroupBy(l => l.Producto.Id).FirstOrDefault(g => g.Count() > 1);
        if (repetido is not null)
        {
            return Resultado.Fallo($"\"{repetido.First().Producto.Nombre}\" está dos veces: deje una sola línea con la cantidad total.");
        }

        if (lineas.Any(l => l.Cantidad <= 0))
        {
            return Resultado.Fallo("La cantidad de cada producto debe ser mayor que cero.");
        }

        if (lineas.Any(l => l.CostoUnitario < Money.Cero))
        {
            return Resultado.Fallo("El precio de compra no puede ser negativo.");
        }

        if (cargosAdicionales < Money.Cero)
        {
            return Resultado.Fallo("Los cargos adicionales no pueden ser negativos.");
        }

        // Cada cifra puede caber por su lado y no el resultado.
        var enorme = lineas.FirstOrDefault(l => l.CostoUnitario * l.Cantidad > Money.MaximoRegistrable);
        if (enorme is not null)
        {
            return Resultado.Fallo($"El valor de \"{enorme.Producto.Nombre}\" es demasiado grande. Revise la cantidad y el precio de compra.");
        }

        if (lineas.Aggregate(cargosAdicionales, (total, l) => total + (l.CostoUnitario * l.Cantidad)) > Money.MaximoRegistrable)
        {
            return Resultado.Fallo("El total de la compra es demasiado grande. Revise las cantidades, los precios y los cargos.");
        }

        return nota?.Trim().Length > LongitudMaximaNota
            ? Resultado.Fallo($"La nota no puede tener más de {LongitudMaximaNota} caracteres.")
            : Resultado.Exito();
    }
}
