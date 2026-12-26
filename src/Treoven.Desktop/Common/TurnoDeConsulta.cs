namespace Treoven.Desktop.Common;

// Dos consultas pueden cruzarse y la vieja terminar de última. Solo vale la que se pidió al final.
public sealed class TurnoDeConsulta
{
    private int _ultimo;

    public int Pedir() => ++_ultimo;

    public bool EsVigente(int turno) => turno == _ultimo;
}
