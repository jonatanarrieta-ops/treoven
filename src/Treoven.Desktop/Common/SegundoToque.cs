namespace Treoven.Desktop.Common;

// El segundo toque de un doble clic llega con lo del primero ya guardado y el formulario vacío, y parecería un error.
public sealed class SegundoToque(TimeProvider reloj)
{
    // Más largo que el doble clic más lento que deja poner Windows.
    private static readonly TimeSpan DobleClic = TimeSpan.FromSeconds(1);

    private long? _guardadoEn;

    public bool PuedeSer => _guardadoEn is long momento && reloj.GetElapsedTime(momento) < DobleClic;

    public void AnotarGuardado() => _guardadoEn = reloj.GetTimestamp();
}
