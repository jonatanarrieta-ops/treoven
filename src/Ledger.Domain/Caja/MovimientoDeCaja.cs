using Ledger.Domain.Common;

namespace Ledger.Domain.Caja;

public enum TipoDeMovimientoDeCaja
{
    Entrada = 1,
    Retiro = 2,
}

// Plata que se mete o se saca a mano. No se edita ni se borra: un error se corrige registrando el contrario.
public sealed class MovimientoDeCaja : Entidad
{
    public const int LongitudMaximaMotivo = 120;

    internal MovimientoDeCaja(Guid cajaId, TipoDeMovimientoDeCaja tipo, Money valor, string motivo, DateTime momento)
    {
        CajaId = cajaId;
        Tipo = tipo;
        Valor = valor;
        Motivo = motivo;
        Momento = momento;
    }

    private MovimientoDeCaja()
    {
        Motivo = string.Empty;
    }

    public Guid CajaId { get; private set; }

    public TipoDeMovimientoDeCaja Tipo { get; private set; }

    // Siempre positivo: si entra o sale lo dice el tipo.
    public Money Valor { get; private set; }

    public string Motivo { get; private set; }

    public DateTime Momento { get; private set; }

    public static Resultado RevisarMotivo(string? motivo) =>
        string.IsNullOrWhiteSpace(motivo) ? Resultado.Fallo("Escriba el motivo.")
        : motivo.Trim().Length > LongitudMaximaMotivo
            ? Resultado.Fallo($"El motivo no puede tener más de {LongitudMaximaMotivo} caracteres.")
        : Resultado.Exito();

    public HechoDeCaja ComoHecho() => Tipo == TipoDeMovimientoDeCaja.Retiro
        ? new(Momento, RubroDeCaja.Retiros, -Valor, Detalle: Motivo)
        : new(Momento, RubroDeCaja.Entradas, Valor, Detalle: Motivo);
}
