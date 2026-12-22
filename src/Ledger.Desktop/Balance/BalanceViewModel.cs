using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Balance;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Balance;

public sealed partial class BalanceViewModel(IServicioDeBalance servicio, IDialogos dialogos, TimeProvider reloj) : ObservableObject
{
    private BalanceDelPeriodo? _balance;
    private readonly TurnoDeConsulta _turnos = new();
    private bool _cargado;

    public Aviso Aviso { get; } = new();

    // "Todas las fechas" no aplica: un balance siempre es de un periodo con su periodo anterior. "Últimos 3 meses" tampoco:
    // termina en un mes a medias y se compararía con uno que no es igual.
    public IReadOnlyList<OpcionDePeriodo> OpcionesDePeriodo { get; } =
        [.. Periodos.Opciones.Where(p => p.Periodo is not (Periodo.Todo or Periodo.UltimosTresMeses))];

    public ObservableCollection<LineaDeDinero> DineroPorMetodo { get; } = [];

    public ObservableCollection<LeyendaDeCanal> Canales { get; } = [];

    public ObservableCollection<BarraVertical> VentasEnElTiempo { get; } = [];

    public ObservableCollection<BarraHorizontal> Categorias { get; } = [];

    public ObservableCollection<BarraVertical> Comparacion { get; } = [];

    public ObservableCollection<BalanceResumen> Guardados { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EligeFechas))]
    public partial OpcionDePeriodo? PeriodoSeleccionado { get; set; }

    [ObservableProperty]
    public partial DateTime? Desde { get; set; }

    [ObservableProperty]
    public partial DateTime? Hasta { get; set; }

    [ObservableProperty]
    public partial string TextoPeriodo { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string UtilidadNeta { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EsGanancia { get; set; } = true;

    [ObservableProperty]
    public partial string TextoComparacion { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string VentasBrutas { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Comisiones { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string VentasNetas { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CostoVendido { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string UtilidadBruta { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string GastosFijos { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string GastosVariables { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Gastos { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Compras { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DineroRecibido { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PorCobrar { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string UnidadesEnStock { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string InventarioACosto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string InventarioAPrecioDeVenta { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CabeceraPorCobrar { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CabeceraInventario { get; set; } = string.Empty;

    // Solo se conoce el precio de venta de hoy: en un periodo pasado no se muestra (RF-BAL-05).
    [ObservableProperty]
    public partial bool MuestraPrecioDeVenta { get; set; }

    [ObservableProperty]
    public partial double VentasPresenciales { get; set; }

    [ObservableProperty]
    public partial double VentasVirtuales { get; set; }

    [ObservableProperty]
    public partial string PorcentajePresencial { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PorcentajeVirtual { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HayVentas { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoGuardar))]
    public partial bool YaGuardado { get; set; }

    public bool EligeFechas => PeriodoSeleccionado?.Periodo == Periodo.Rango;

    public string TextoGuardar => YaGuardado ? "Balance guardado" : "Guardar balance";

    public bool SinGuardados => Guardados.Count == 0;

    public async Task CargarAsync()
    {
        if (!_cargado)
        {
            var hoy = reloj.GetLocalNow().Date;
            Desde = new DateTime(hoy.Year, hoy.Month, 1);
            Hasta = hoy;
            PeriodoSeleccionado = OpcionesDePeriodo.First(p => p.Periodo == Periodo.EsteMes);
        }

        await CalcularAsync();
        await CargarGuardadosAsync();
        _cargado = true;
    }

    async partial void OnPeriodoSeleccionadoChanged(OpcionDePeriodo? value)
    {
        if (_cargado)
        {
            await CalcularAsync();
        }
    }

    async partial void OnDesdeChanged(DateTime? value)
    {
        if (_cargado && EligeFechas)
        {
            await CalcularAsync();
        }
    }

    async partial void OnHastaChanged(DateTime? value)
    {
        if (_cargado && EligeFechas)
        {
            await CalcularAsync();
        }
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (_balance is not { } balance)
        {
            return;
        }

        var resultado = await servicio.GuardarAsync(balance.Desde, balance.Hasta);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarAdvertencia(resultado.Error!);
            return;
        }

        YaGuardado = true;
        await CargarGuardadosAsync();
        Aviso.MostrarExito($"Balance del {TextoPeriodo} guardado en el historial.");
    }

    [RelayCommand]
    private async Task VerGuardadoAsync(BalanceResumen? guardado)
    {
        if (guardado is null)
        {
            return;
        }

        _cargado = false;
        PeriodoSeleccionado = OpcionesDePeriodo.First(p => p.Periodo == Periodo.Rango);
        Desde = guardado.Desde.ToDateTime(TimeOnly.MinValue);
        Hasta = guardado.Hasta.ToDateTime(TimeOnly.MinValue);
        _cargado = true;
        await CalcularAsync();
    }

    [RelayCommand]
    private async Task EliminarGuardadoAsync(BalanceResumen? guardado)
    {
        if (guardado is null
            || !await dialogos.ConfirmarAsync(
                "Eliminar balance guardado",
                $"¿Eliminar la copia del balance del {Rango(guardado.Desde, guardado.Hasta)}? Las ventas y gastos no se tocan.",
                "Eliminar"))
        {
            return;
        }

        var resultado = await servicio.EliminarGuardadoAsync(guardado.Id);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        await CargarGuardadosAsync();
        YaGuardado = _balance is { } b && Guardados.Any(g => g.Desde == b.Desde && g.Hasta == b.Hasta);
        Aviso.MostrarExito("Balance guardado eliminado.");
    }

    private async Task CalcularAsync()
    {
        var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().Date);
        var (desde, hasta) = Periodos.Resolver(
            PeriodoSeleccionado?.Periodo ?? Periodo.EsteMes,
            hoy,
            Desde is DateTime d ? DateOnly.FromDateTime(d) : null,
            Hasta is DateTime h ? DateOnly.FromDateTime(h) : null);
        if (desde is not DateOnly inicio || hasta is not DateOnly fin)
        {
            Aviso.MostrarError("Elija las fechas del balance.");
            return;
        }

        Aviso.Ocultar();
        int turno = _turnos.Pedir();
        var balance = await servicio.CalcularAsync(inicio, fin);
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        _balance = balance;
        Mostrar(balance);
    }

    private void Mostrar(BalanceDelPeriodo balance)
    {
        var i = balance.Datos.Indicadores;
        TextoPeriodo = Rango(balance.Desde, balance.Hasta);
        EsGanancia = i.UtilidadNeta.Valor >= 0;
        UtilidadNeta = FormatoMoneda.Formatear(i.UtilidadNeta.Valor);
        decimal diferencia = i.UtilidadNeta.Valor - balance.UtilidadAnterior;
        string anterior = Rango(balance.DesdeAnterior, balance.HastaAnterior);
        TextoComparacion = !balance.AnteriorTieneDatos
            ? $"No hay ventas ni gastos del {anterior} para comparar."
            : diferencia switch
            {
                > 0 => $"{FormatoMoneda.Formatear(diferencia)} más que del {anterior}",
                < 0 => $"{FormatoMoneda.Formatear(-diferencia)} menos que del {anterior}",
                _ => $"Igual que del {anterior}",
            };

        VentasBrutas = FormatoMoneda.Formatear(i.VentasBrutas.Valor);
        Comisiones = FormatoMoneda.Formatear(i.Comisiones.Valor);
        VentasNetas = FormatoMoneda.Formatear(i.VentasNetas.Valor);
        CostoVendido = FormatoMoneda.Formatear(i.CostoVendido.Valor);
        UtilidadBruta = FormatoMoneda.Formatear(i.UtilidadBruta.Valor);
        GastosFijos = FormatoMoneda.Formatear(i.GastosFijos.Valor);
        GastosVariables = FormatoMoneda.Formatear(i.GastosVariables.Valor);
        Gastos = FormatoMoneda.Formatear(i.Gastos.Valor);
        Compras = FormatoMoneda.Formatear(i.Compras.Valor);
        DineroRecibido = FormatoMoneda.Formatear(i.DineroRecibido.Valor);
        PorCobrar = FormatoMoneda.Formatear(i.PorCobrar.Valor);
        UnidadesEnStock = i.UnidadesEnStock == 1 ? "1 unidad" : $"{i.UnidadesEnStock.ToString("N0", CultureInfo.CurrentCulture)} unidades";
        InventarioACosto = FormatoMoneda.Formatear(i.InventarioACosto.Valor);
        InventarioAPrecioDeVenta = FormatoMoneda.Formatear(i.InventarioAPrecioDeVenta.Valor);
        bool llegaAHoy = balance.Hasta >= DateOnly.FromDateTime(reloj.GetLocalNow().Date);
        string corte = llegaAHoy ? "hoy" : "al " + balance.Hasta.ToString("d MMM yyyy", CultureInfo.CurrentCulture);
        CabeceraPorCobrar = $"Por cobrar {corte}";
        CabeceraInventario = $"Inventario {corte}";
        MuestraPrecioDeVenta = llegaAHoy;
        DineroPorMetodo.Reemplazar(balance.Datos.DineroPorMetodo.Select(m => new LineaDeDinero(m.Etiqueta, FormatoMoneda.Formatear(m.Monto))));

        decimal presencial = balance.Datos.PorCanal.Where(c => !c.EsVirtual).Sum(c => c.Monto);
        decimal virtuales = balance.Datos.PorCanal.Where(c => c.EsVirtual).Sum(c => c.Monto);
        HayVentas = presencial + virtuales > 0;
        VentasPresenciales = (double)presencial;
        VentasVirtuales = (double)virtuales;
        PorcentajePresencial = Porcentaje(presencial, presencial + virtuales);
        PorcentajeVirtual = Porcentaje(virtuales, presencial + virtuales);
        Canales.Reemplazar(balance.Datos.PorCanal.Select(c => new LeyendaDeCanal(c.Canal, FormatoMoneda.Formatear(c.Monto), c.EsVirtual)));

        VentasEnElTiempo.Reemplazar(Graficas.VentasEnElTiempo(balance.Datos.PorDia, balance.Desde, balance.Hasta));
        Categorias.Reemplazar(Graficas.PorCategoria(balance.Datos.PorCategoria));
        // Sin datos del periodo anterior, una barra en cero confundiría: no se muestra la comparación.
        Comparacion.Reemplazar(balance.AnteriorTieneDatos ? Graficas.Comparacion(i.UtilidadNeta.Valor, balance.UtilidadAnterior) : []);
        YaGuardado = balance.YaGuardado;
    }

    private async Task CargarGuardadosAsync()
    {
        Guardados.Reemplazar(await servicio.ListarGuardadosAsync());
        OnPropertyChanged(nameof(SinGuardados));
    }

    private static string Porcentaje(decimal parte, decimal total) =>
        total <= 0 ? "0 %" : $"{Math.Round(parte * 100 / total, 0, MidpointRounding.AwayFromZero).ToString(CultureInfo.CurrentCulture)} %";

    // "1 al 31 de diciembre de 2026", "28 de noviembre al 4 de diciembre de 2026" o "5 de diciembre de 2026".
    public static string Rango(DateOnly desde, DateOnly hasta)
    {
        var cultura = CultureInfo.CurrentCulture;
        if (desde == hasta)
        {
            return hasta.ToString("d 'de' MMMM 'de' yyyy", cultura);
        }

        string inicio = desde.Year != hasta.Year
            ? desde.ToString("d 'de' MMMM 'de' yyyy", cultura)
            : desde.Month != hasta.Month ? desde.ToString("d 'de' MMMM", cultura) : desde.Day.ToString(cultura);
        return $"{inicio} al {hasta.ToString("d 'de' MMMM 'de' yyyy", cultura)}";
    }
}
