using Ledger.Application.Caja;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Caja;

public enum AntesDeCobrar
{
    Cobrar,
    Cancelar,
}

public interface IVentanasDeCaja
{
    // Esperado: lo que debe haber en el cajón. Verdadero si se registró; falso si se cerró sin registrar.
    Task<bool> MoverPlataAsync(decimal esperado);

    // Estado: de él sale la plata que entró después, si la caja es de otro día. Verdadero si la caja quedó cerrada.
    Task<bool> CerrarAsync(DiaDeCaja caja, EstadoDeCaja estado);

    // La pregunta solo se muestra con la primera venta del día, si no hay caja; si no, devuelve Cobrar. Justo antes se llama a
    // revisar: si la venta no se puede registrar, devuelve Cancelar sin preguntar.
    Task<AntesDeCobrar> PreguntarPorLaCajaAsync(Func<Task<bool>> revisar);
}

public sealed class VentanasDeCaja(IServiceProvider servicios) : IVentanasDeCaja
{
    public Task<bool> MoverPlataAsync(decimal esperado) =>
        servicios.GetRequiredService<VentanaMoverPlata>().MostrarAsync(esperado);

    public Task<bool> CerrarAsync(DiaDeCaja caja, EstadoDeCaja estado) =>
        Task.FromResult(servicios.GetRequiredService<VentanaCerrarCaja>().Mostrar(caja, estado));

    public Task<AntesDeCobrar> PreguntarPorLaCajaAsync(Func<Task<bool>> revisar)
    {
        // La ventana se crea solo si hay que preguntar: WPF retiene la que se crea y nunca se abre, y esto pasa en cada venta.
        var pregunta = servicios.GetRequiredService<AbrirAntesDeCobrarViewModel>();
        return pregunta.PreguntarAsync(revisar, () => new VentanaAbrirAntesDeCobrar(pregunta).Mostrar());
    }
}
