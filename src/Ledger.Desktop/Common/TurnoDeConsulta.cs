namespace Ledger.Desktop.Common;

// Si se cambian los filtros rápido, dos consultas pueden cruzarse y la vieja terminar de última: solo se muestra el
// resultado de la última que se pidió.
public sealed class TurnoDeConsulta
{
    private int _ultimo;

    public int Pedir() => ++_ultimo;

    public bool EsVigente(int turno) => turno == _ultimo;
}
