using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Respaldos;
using Ledger.Desktop.Ajustes;
using Ledger.Desktop.Common;
using Ledger.Desktop.Shell;

namespace Ledger.Desktop.Respaldos;

public sealed record FilaDeRespaldo(string Ruta, string Nombre, string Fecha, string Tipo, string Tamano);

public sealed partial class RespaldosViewModel(
    IServicioDeRespaldos respaldos, IDialogos dialogos, IAccionesDelSistema sistema, BloqueoDelPrograma bloqueo,
    TimeProvider reloj)
    : ObservableObject, ISeccionDeAjustes
{
    private const string FaltaDevolverLasFotos =
        "No se pudo restaurar el respaldo. Las ventas y los demás datos siguen como estaban, pero otro programa no dejó " +
        "devolver las fotos a su sitio.\n\nLedger se va a reiniciar para devolverlas.";

    public ObservableCollection<FilaDeRespaldo> Respaldos { get; } = [];

    public Aviso Aviso { get; } = new();

    public string Carpeta => respaldos.CarpetaPropia;

    [ObservableProperty]
    public partial string UltimoRespaldo { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CuandoFueElUltimo { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CantidadDeRespaldos { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(
        nameof(HacerRespaldoCommand), nameof(GuardarEnCarpetaCommand), nameof(RestaurarCommand), nameof(RestaurarDesdeArchivoCommand))]
    public partial bool Ocupado { get; set; }

    private bool Libre => !Ocupado;

    public async Task CargarAsync()
    {
        var lista = await respaldos.ListarAsync();
        Colecciones.Reemplazar(Respaldos, lista.Select(r => new FilaDeRespaldo(
            r.Ruta, r.Nombre, r.Fecha.ToString("dddd d 'de' MMMM, h:mm tt", CultureInfo.CurrentCulture), NombreDelTipo(r.Tipo), Tamano(r.Bytes))));

        var ultimo = lista.Count > 0 ? lista[0] : null;
        UltimoRespaldo = ultimo is null ? "Ninguno todavía" : ultimo.Fecha.ToString("d 'de' MMMM", CultureInfo.CurrentCulture);
        CuandoFueElUltimo = ultimo is null ? "Se hace uno solo cada día al abrir el programa" : Hace(ultimo.Fecha);
        CantidadDeRespaldos = lista.Count == 1 ? "1 respaldo" : $"{lista.Count} respaldos";
    }

    public static string NombreDelTipo(TipoDeRespaldo tipo) => tipo switch
    {
        TipoDeRespaldo.Automatico => "Automático",
        TipoDeRespaldo.AntesDeRestaurar => "Antes de restaurar",
        TipoDeRespaldo.AntesDeActualizar => "Antes de actualizar",
        _ => "Manual",
    };

    public static string Tamano(long bytes) => bytes switch
    {
        < 1024 * 1024 => $"{Math.Max(1, bytes / 1024)} KB",
        _ => (bytes / (1024d * 1024d)).ToString("0.0 'MB'", CultureInfo.CurrentCulture),
    };

    [RelayCommand(CanExecute = nameof(Libre))]
    private async Task HacerRespaldoAsync() =>
        await TrabajarAsync(async () =>
        {
            var resultado = await respaldos.CrearManualAsync(respaldos.CarpetaPropia);
            MostrarResultado(resultado, "Respaldo listo. Quedó guardado en la carpeta de respaldos del programa.");
        });

    [RelayCommand(CanExecute = nameof(Libre))]
    private async Task GuardarEnCarpetaAsync()
    {
        string? carpeta = dialogos.ElegirCarpeta("Elija la memoria USB o la carpeta donde guardar el respaldo");
        if (carpeta is null)
        {
            return;
        }

        await TrabajarAsync(async () =>
        {
            var resultado = await respaldos.CrearManualAsync(carpeta);
            MostrarResultado(resultado, $"Respaldo guardado en {carpeta}. Guárdelo en un lugar seguro, fuera de este computador.");
        });
    }

    [RelayCommand(CanExecute = nameof(Libre))]
    private async Task RestaurarAsync(FilaDeRespaldo? fila)
    {
        if (fila is not null)
        {
            await RestaurarArchivoAsync(fila.Ruta, $"del {fila.Fecha}");
        }
    }

    [RelayCommand(CanExecute = nameof(Libre))]
    private async Task RestaurarDesdeArchivoAsync()
    {
        string? archivo = dialogos.ElegirRespaldo();
        if (archivo is not null)
        {
            await RestaurarArchivoAsync(archivo, Path.GetFileName(archivo));
        }
    }

    [RelayCommand]
    private void AbrirCarpeta() => sistema.AbrirCarpeta(respaldos.CarpetaPropia);

    private async Task RestaurarArchivoAsync(string archivo, string descripcion)
    {
        if (!await dialogos.ConfirmarAsync(
                "Restaurar respaldo",
                $"Todos los datos de ahora se cambiarán por los del respaldo {descripcion}.\n\n" +
                "Antes se guarda una copia de lo actual, por si se arrepiente. Al terminar, el programa se reiniciará.\n\n" +
                "Después entrará con la contraseña que tenía el día de ese respaldo; el código de recuperación también será " +
                "el de ese día.",
                "Continuar"))
        {
            return;
        }

        string? contrasena = await dialogos.PedirContrasenaAsync(
            "Confirme con su contraseña", "Por seguridad, escriba la contraseña con la que entra al programa.", "Restaurar");
        if (contrasena is null)
        {
            return;
        }

        await RestaurarSinUsarElProgramaAsync(archivo, contrasena);
    }

    private async Task RestaurarSinUsarElProgramaAsync(string archivo, string contrasena)
    {
        FinDeLaRestauracion? fin = null;
        bloqueo.Activar("Restaurando el respaldo…");
        try
        {
            await TrabajarAsync(async () =>
            {
                var resultado = await respaldos.RestaurarAsync(archivo, contrasena);
                if (resultado.EsExitoso)
                {
                    fin = resultado.Valor;
                }
                else
                {
                    Aviso.MostrarError(resultado.Error!);
                }
            });
        }
        finally
        {
            if (fin is null)
            {
                bloqueo.Quitar();
            }
            else
            {
                await ReiniciarAsync(fin.Value);
            }
        }
    }

    // El programa sigue bloqueado hasta que se cierra: lo que hay en pantalla es de la base anterior.
    private async Task ReiniciarAsync(FinDeLaRestauracion fin)
    {
        try
        {
            if (fin == FinDeLaRestauracion.FaltaDevolverLasFotos)
            {
                await dialogos.AvisarAsync("Restaurar respaldo", FaltaDevolverLasFotos);
            }
        }
        finally
        {
            sistema.Reiniciar();
        }
    }

    private async Task TrabajarAsync(Func<Task> trabajo)
    {
        Ocupado = true;
        Aviso.Ocultar();
        try
        {
            await trabajo();
            await CargarAsync();
        }
        finally
        {
            Ocupado = false;
        }
    }

    private void MostrarResultado(Domain.Common.Resultado<string> resultado, string exito)
    {
        if (resultado.EsExitoso)
        {
            Aviso.MostrarExito(exito);
        }
        else
        {
            Aviso.MostrarError(resultado.Error!);
        }
    }

    private string Hace(DateTime fecha)
    {
        var diferencia = reloj.GetLocalNow().DateTime - fecha;
        return diferencia.TotalMinutes switch
        {
            < 2 => "Hace un momento",
            < 60 => $"Hace {(int)diferencia.TotalMinutes} minutos",
            < 120 => "Hace una hora",
            < 60 * 24 => $"Hace {(int)diferencia.TotalHours} horas",
            < 60 * 48 => "Ayer",
            _ => $"Hace {(int)diferencia.TotalDays} días",
        };
    }
}
