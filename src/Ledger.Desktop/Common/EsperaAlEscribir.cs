namespace Ledger.Desktop.Common;

// Se espera a que deje de escribir un momento para no consultar la base en cada tecla.
public sealed class EsperaAlEscribir(TimeProvider? reloj = null)
{
    private static readonly TimeSpan Pausa = TimeSpan.FromMilliseconds(300);

    private int _ultimaTecla;

    // false si llegó otra tecla durante la pausa: la búsqueda de esa tecla reemplaza a esta.
    public async Task<bool> EsperarAsync()
    {
        int tecla = ++_ultimaTecla;
        await Task.Delay(Pausa, reloj ?? TimeProvider.System);
        return tecla == _ultimaTecla;
    }
}
