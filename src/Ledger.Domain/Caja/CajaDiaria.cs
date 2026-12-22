using Ledger.Domain.Common;

namespace Ledger.Domain.Caja;

// La plata del cajón en un día calendario (ADR-0009 y ADR-0013). No se llama Caja: chocaría con el nombre del módulo.
public sealed class CajaDiaria : Entidad
{
    public const int LongitudMaximaNota = 200;

    private const string ValorDemasiadoGrande = "El valor es demasiado grande. Revíselo.";

    private readonly List<MovimientoDeCaja> _movimientos = [];

    private CajaDiaria()
    {
    }

    public DateOnly Dia { get; private set; }

    public Money Base { get; private set; }

    public DateTime Abierta { get; private set; }

    public DateTime? Cerrada { get; private set; }

    public Money? Contado { get; private set; }

    public string? Nota { get; private set; }

    // La cuenta como estaba al cerrar: lo que se corrija después no la cambia (ADR-0013).
    public CuentaDeCaja? Cierre { get; private set; }

    public IReadOnlyList<MovimientoDeCaja> Movimientos => _movimientos;

    public bool EstaCerrada => Cerrada is not null;

    // Negativa si falta plata; positiva si sobra.
    public Money? Diferencia => Contado is { } contado && Cierre is { } cierre ? Comparar(contado, cierre) : null;

    public static Resultado<CajaDiaria> Abrir(Money baseInicial, DateTime ahora) =>
        baseInicial < Money.Cero ? Resultado.Fallo<CajaDiaria>("La plata para empezar no puede ser negativa.")
        : baseInicial > Money.MaximoRegistrable ? Resultado.Fallo<CajaDiaria>(ValorDemasiadoGrande)
        : Resultado.Exito(new CajaDiaria { Dia = DateOnly.FromDateTime(ahora), Base = baseInicial, Abierta = ahora });

    // Esperado es lo que debe haber en el cajón en este momento.
    public Resultado<MovimientoDeCaja> Mover(
        TipoDeMovimientoDeCaja tipo, Money valor, string? motivo, Money esperado, DateTime ahora)
    {
        if (!Enum.IsDefined(tipo))
        {
            throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "No es una entrada ni un retiro.");
        }

        if (EstaCerrada)
        {
            return Resultado.Fallo<MovimientoDeCaja>("La caja está cerrada.");
        }

        if (Dia != DateOnly.FromDateTime(ahora))
        {
            return Resultado.Fallo<MovimientoDeCaja>("Esa caja es de otro día. Ciérrela y abra la de hoy.");
        }

        if ((RevisarValor(tipo, valor, esperado).Error ?? RevisarMotivo(motivo).Error) is { } error)
        {
            return Resultado.Fallo<MovimientoDeCaja>(error);
        }

        var movimiento = new MovimientoDeCaja(Id, tipo, valor, motivo!.Trim(), ahora);
        _movimientos.Add(movimiento);
        return Resultado.Exito(movimiento);
    }

    // También cierra la de un día pasado que quedó abierta.
    public Resultado Cerrar(CuentaDeCaja cuenta, Money contado, string? nota, DateTime ahora)
    {
        ArgumentNullException.ThrowIfNull(cuenta);
        if (cuenta.Base != Base)
        {
            throw new ArgumentException("La cuenta es de otra caja: empieza con otra base.", nameof(cuenta));
        }

        if (EstaCerrada)
        {
            return Resultado.Fallo("La caja ya está cerrada.");
        }

        if (contado < Money.Cero)
        {
            return Resultado.Fallo("Lo contado no puede ser negativo.");
        }

        if (contado > Money.MaximoRegistrable)
        {
            return Resultado.Fallo(ValorDemasiadoGrande);
        }

        string? notaLimpia = string.IsNullOrWhiteSpace(nota) ? null : nota.Trim();
        if (notaLimpia?.Length > LongitudMaximaNota)
        {
            return Resultado.Fallo($"La nota no puede tener más de {LongitudMaximaNota} caracteres.");
        }

        if (Comparar(contado, cuenta) != Money.Cero && notaLimpia is null)
        {
            return Resultado.Fallo("No cuadra: escriba qué pasó.");
        }

        Cerrada = ahora;
        Contado = contado;
        Nota = notaLimpia;
        Cierre = cuenta;
        return Resultado.Exito();
    }

    public Resultado Reabrir(DateOnly hoy)
    {
        if (!EstaCerrada)
        {
            return Resultado.Fallo("La caja no está cerrada.");
        }

        if (Dia != hoy)
        {
            return Resultado.Fallo("Solo se puede volver a abrir la caja de hoy.");
        }

        Cerrada = null;
        Contado = null;
        Nota = null;
        Cierre = null;
        return Resultado.Exito();
    }

    // En el cajón no hay centavos: se compara en pesos enteros, como se ve en pantalla. Lo guardado queda exacto.
    private static Money Comparar(Money contado, CuentaDeCaja cuenta) => contado.EnPesos() - cuenta.Esperado.EnPesos();

    private static Resultado RevisarValor(TipoDeMovimientoDeCaja tipo, Money valor, Money esperado) =>
        valor <= Money.Cero ? Resultado.Fallo("El valor debe ser mayor que cero.")
        : valor > Money.MaximoRegistrable ? Resultado.Fallo(ValorDemasiadoGrande)
        : tipo == TipoDeMovimientoDeCaja.Retiro && valor > esperado.EnPesos()
            ? Resultado.Fallo("No puede sacar más de lo que debe haber en el cajón.")
        : Resultado.Exito();

    private static Resultado RevisarMotivo(string? motivo) =>
        string.IsNullOrWhiteSpace(motivo) ? Resultado.Fallo("Escriba el motivo.")
        : motivo.Trim().Length > MovimientoDeCaja.LongitudMaximaMotivo
            ? Resultado.Fallo($"El motivo no puede tener más de {MovimientoDeCaja.LongitudMaximaMotivo} caracteres.")
        : Resultado.Exito();
}
