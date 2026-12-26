namespace Treoven.Desktop.Common;

public sealed class EsperaAlEscribir(TimeProvider? reloj = null)
{
    private static readonly TimeSpan Pausa = TimeSpan.FromMilliseconds(300);

    private int _ultimaTecla;

    public async Task<bool> EsperarAsync()
    {
        int tecla = ++_ultimaTecla;
        await Task.Delay(Pausa, reloj ?? TimeProvider.System);
        return tecla == _ultimaTecla;
    }
}
