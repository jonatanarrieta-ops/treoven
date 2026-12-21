namespace Ledger.Domain.Common;

// Para errores esperados del negocio (validaciones). Las excepciones quedan para fallos inesperados.
public class Resultado
{
    private protected Resultado(string? error) => Error = error;

    public bool EsExitoso => Error is null;

    public string? Error { get; }

    public static Resultado Exito() => new(null);

    public static Resultado<T> Exito<T>(T valor) => new(valor, null);

    public static Resultado Fallo(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new(error);
    }

    public static Resultado<T> Fallo<T>(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new(default, error);
    }
}

public sealed class Resultado<T> : Resultado
{
    private readonly T? _valor;

    internal Resultado(T? valor, string? error)
        : base(error) => _valor = valor;

    public T Valor => EsExitoso
        ? _valor!
        : throw new InvalidOperationException("No hay valor: la operación falló. " + Error);
}
