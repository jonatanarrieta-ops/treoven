using Microsoft.Extensions.DependencyInjection;
using Treoven.Application.Caja;

namespace Treoven.Desktop.Caja;

public enum AntesDeCobrar
{
    Cobrar,
    Cancelar,
}

public interface IVentanasDeCaja
{
    Task<bool> MoverPlataAsync(decimal esperado);

    Task<bool> CerrarAsync(DiaDeCaja caja, EstadoDeCaja estado);

    Task<AntesDeCobrar> PreguntarPorLaCajaAsync(Func<Task<bool>> sePuedeVender);
}

public sealed class VentanasDeCaja(IServiceProvider servicios) : IVentanasDeCaja
{
    public Task<bool> MoverPlataAsync(decimal esperado) =>
        servicios.GetRequiredService<VentanaMoverPlata>().MostrarAsync(esperado);

    public Task<bool> CerrarAsync(DiaDeCaja caja, EstadoDeCaja estado) =>
        Task.FromResult(servicios.GetRequiredService<VentanaCerrarCaja>().Mostrar(caja, estado));

    public Task<AntesDeCobrar> PreguntarPorLaCajaAsync(Func<Task<bool>> sePuedeVender)
    {
        // La ventana se crea solo si hay que preguntar. WPF retiene la que se crea y nunca se abre, y esto pasa en cada venta.
        var pregunta = servicios.GetRequiredService<AbrirAntesDeCobrarViewModel>();
        return pregunta.PreguntarAsync(sePuedeVender, () => new VentanaAbrirAntesDeCobrar(pregunta).Mostrar());
    }
}
