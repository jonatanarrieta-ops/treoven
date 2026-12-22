using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Configuracion;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Ajustes;

// TextoDeMarca dice qué significa Marcado en su lista; nulo si esa lista no lleva marca.
public sealed record FilaDeLista(
    Guid Id, string Nombre, bool Activo, bool Marcado, string? TextoDeMarca, string Usos, bool SePuedeBorrar)
{
    public bool LlevaMarca => TextoDeMarca is not null;

    // Lo que dice un lector de pantalla en su casilla.
    public string LecturaDeMarca => $"{TextoDeMarca}: {Nombre}";
}

// Métodos de pago, canales de venta y categorías (RF-CFG-02): una sola pantalla que cambia de lista.
public sealed partial class ListasViewModel(IServicioDeListas listas, IDialogos dialogos)
    : ObservableObject, ISeccionDeAjustes
{
    public ObservableCollection<FilaDeLista> Elementos { get; } = [];

    public Aviso Aviso { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsCanales), nameof(EsMetodos), nameof(EsCategorias), nameof(Explicacion), nameof(TextoDeMarca),
        nameof(LlevaMarca))]
    public partial TipoDeLista Tipo { get; set; } = TipoDeLista.MetodosDePago;

    [ObservableProperty]
    public partial string NombreNuevo { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool NuevoMarcado { get; set; }

    public bool EsCanales
    {
        get => Tipo == TipoDeLista.CanalesDeVenta;
        set => CambiarSi(value, TipoDeLista.CanalesDeVenta);
    }

    public bool EsMetodos
    {
        get => Tipo == TipoDeLista.MetodosDePago;
        set => CambiarSi(value, TipoDeLista.MetodosDePago);
    }

    public bool EsCategorias
    {
        get => Tipo == TipoDeLista.Categorias;
        set => CambiarSi(value, TipoDeLista.Categorias);
    }

    public string Explicacion => Tipo switch
    {
        TipoDeLista.MetodosDePago =>
            "Las formas en que le pagan. Marque las que van al cajón: el cambio vale para lo que cobre desde ahora.",
        TipoDeLista.CanalesDeVenta => "Por dónde llegan las ventas. Los virtuales cuentan aparte en el Balance.",
        _ => "Para agrupar los productos y filtrar al vender.",
    };

    public string? TextoDeMarca => Tipo switch
    {
        TipoDeLista.MetodosDePago => "Va al cajón",
        TipoDeLista.CanalesDeVenta => "Es virtual",
        _ => null,
    };

    public bool LlevaMarca => TextoDeMarca is not null;

    public async Task CargarAsync()
    {
        string unidad = Tipo switch
        {
            TipoDeLista.MetodosDePago => "pago",
            TipoDeLista.CanalesDeVenta => "venta",
            _ => "producto",
        };
        var lista = await listas.ListarAsync(Tipo);
        Colecciones.Reemplazar(Elementos, lista.Select(e => new FilaDeLista(
            e.Id,
            e.Nombre,
            e.Activo,
            e.Marcado,
            TextoDeMarca,
            e.Usos switch
            {
                0 => "Sin usar todavía",
                1 => $"Usado en 1 {unidad}",
                _ => $"Usado en {e.Usos} {unidad}s",
            },
            e.Usos == 0)));
    }

    async partial void OnTipoChanged(TipoDeLista value)
    {
        Aviso.Ocultar();
        NombreNuevo = string.Empty;
        NuevoMarcado = false;
        await CargarAsync();
    }

    [RelayCommand]
    private async Task AgregarAsync()
    {
        if (await HacerAsync(() => listas.CrearAsync(Tipo, NombreNuevo, NuevoMarcado)))
        {
            NombreNuevo = string.Empty;
            NuevoMarcado = false;
        }
    }

    [RelayCommand]
    private async Task RenombrarAsync(FilaDeLista? fila)
    {
        if (fila is null)
        {
            return;
        }

        string? nombre = await dialogos.PedirTextoAsync("Cambiar nombre", $"Nuevo nombre para \"{fila.Nombre}\".", "Guardar");
        if (nombre is not null)
        {
            await HacerAsync(() => listas.RenombrarAsync(Tipo, fila.Id, nombre));
        }
    }

    [RelayCommand]
    private Task CambiarActivoAsync(FilaDeLista? fila) =>
        fila is null ? Task.CompletedTask : HacerAsync(() => listas.CambiarActivoAsync(Tipo, fila.Id, !fila.Activo));

    [RelayCommand]
    private Task CambiarMarcaAsync(FilaDeLista? fila) =>
        fila is null ? Task.CompletedTask : HacerAsync(() => listas.CambiarMarcaAsync(Tipo, fila.Id, !fila.Marcado));

    [RelayCommand]
    private Task SubirAsync(FilaDeLista? fila) =>
        fila is null ? Task.CompletedTask : HacerAsync(() => listas.MoverAsync(Tipo, fila.Id, -1));

    [RelayCommand]
    private Task BajarAsync(FilaDeLista? fila) =>
        fila is null ? Task.CompletedTask : HacerAsync(() => listas.MoverAsync(Tipo, fila.Id, 1));

    [RelayCommand]
    private async Task EliminarAsync(FilaDeLista? fila)
    {
        if (fila is not null
            && await dialogos.ConfirmarAsync("Eliminar", $"¿Eliminar \"{fila.Nombre}\"? No se ha usado en ninguna parte.", "Eliminar"))
        {
            await HacerAsync(() => listas.EliminarAsync(Tipo, fila.Id));
        }
    }

    private async Task<bool> HacerAsync(Func<Task<Resultado>> accion)
    {
        var resultado = await accion();
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);

            // El interruptor Activo o la casilla ya cambió en pantalla: se vuelve a leer la lista para que muestre lo guardado.
            await CargarAsync();
            return false;
        }

        Aviso.Ocultar();
        await CargarAsync();
        return true;
    }

    private void CambiarSi(bool elegido, TipoDeLista tipo)
    {
        if (elegido)
        {
            Tipo = tipo;
        }
    }
}
