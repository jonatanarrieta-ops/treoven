using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Gastos;
using Ledger.Desktop.Common;
using Ledger.Domain.Gastos;

namespace Ledger.Desktop.Gastos;

public sealed record OpcionDeTipo(TipoGasto? Tipo, string Nombre);

// Lista de gastos con filtros y, a la derecha, el formulario para registrar uno nuevo o corregir el elegido.
public sealed partial class GastosViewModel(IServicioDeGastos servicio, IDialogos dialogos, TimeProvider reloj) : ObservableObject
{
    private readonly EsperaAlEscribir _espera = new();
    private readonly TurnoDeConsulta _turnos = new();
    private bool _cargado;
    private readonly RecargaDeLista _recarga = new();

    public Aviso Aviso { get; } = new();

    public ObservableCollection<GastoResumen> Gastos { get; } = [];

    public ObservableCollection<string> Conceptos { get; } = [];

    public ObservableCollection<string> Proveedores { get; } = [];

    public IReadOnlyList<OpcionDeTipo> Tipos { get; } =
    [
        new(null, "Todos"),
        new(TipoGasto.Fijo, "Fijos"),
        new(TipoGasto.Variable, "Variables"),
    ];

    public IReadOnlyList<OpcionDePeriodo> OpcionesDePeriodo { get; } = Periodos.Opciones;

    [ObservableProperty]
    public partial string Texto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial OpcionDeTipo? TipoSeleccionado { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EligeFechas))]
    public partial OpcionDePeriodo? PeriodoSeleccionado { get; set; }

    [ObservableProperty]
    public partial DateTime? Desde { get; set; }

    [ObservableProperty]
    public partial DateTime? Hasta { get; set; }

    [ObservableProperty]
    public partial string Total { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TotalFijos { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TotalVariables { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool SinResultados { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Editando), nameof(TituloFormulario))]
    public partial GastoResumen? GastoSeleccionado { get; set; }

    // ----- Formulario -----

    [ObservableProperty]
    public partial bool EsFijo { get; set; } = true;

    [ObservableProperty]
    public partial string Concepto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Valor { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime? Fecha { get; set; }

    [ObservableProperty]
    public partial string Proveedor { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Contacto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Nota { get; set; } = string.Empty;

    public bool EligeFechas => PeriodoSeleccionado?.Periodo == Periodo.Rango;

    public bool Editando => GastoSeleccionado is not null;

    public string TituloFormulario => Editando ? "Corregir gasto" : "Nuevo gasto";

    public string TextoCopiar
    {
        get
        {
            var hoy = reloj.GetLocalNow().Date;
            return $"Copiar fijos de {hoy.AddMonths(-1).ToString("MMMM", CultureInfo.CurrentCulture)}";
        }
    }

    public async Task CargarAsync()
    {
        if (!_cargado)
        {
            TipoSeleccionado = Tipos[0];
            PeriodoSeleccionado = Periodos.Opciones.First(p => p.Periodo == Periodo.EsteMes);
            var hoy = reloj.GetLocalNow().Date;
            Desde = new DateTime(hoy.Year, hoy.Month, 1);
            Hasta = hoy;
            LimpiarFormulario();
        }

        await CargarSugerenciasAsync();
        await BuscarAsync();
    }

    async partial void OnTextoChanged(string value)
    {
        if (await _espera.EsperarAsync())
        {
            await BuscarAsync();
        }
    }

    async partial void OnTipoSeleccionadoChanged(OpcionDeTipo? value) => await BuscarSiYaCargoAsync();

    async partial void OnPeriodoSeleccionadoChanged(OpcionDePeriodo? value) => await BuscarSiYaCargoAsync();

    async partial void OnDesdeChanged(DateTime? value) => await BuscarSiYaCargoAsync(soloRango: true);

    async partial void OnHastaChanged(DateTime? value) => await BuscarSiYaCargoAsync(soloRango: true);

    partial void OnGastoSeleccionadoChanged(GastoResumen? value)
    {
        // Al refrescar la lista se vuelve a elegir el mismo gasto: no se pisa lo que se está corrigiendo.
        if (value is null || _recarga.EnCurso)
        {
            return;
        }

        Aviso.Ocultar();
        EsFijo = value.Tipo == TipoGasto.Fijo;
        Concepto = value.Concepto;
        Valor = FormatoMoneda.ParaEditar(value.Valor);
        Fecha = value.Fecha.ToDateTime(TimeOnly.MinValue);
        Proveedor = value.Proveedor ?? string.Empty;
        Contacto = value.Contacto ?? string.Empty;
        Nota = value.Nota ?? string.Empty;
    }

    [RelayCommand]
    private void Nuevo()
    {
        GastoSeleccionado = null;
        LimpiarFormulario();
        Aviso.Ocultar();
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (!FormatoMoneda.TryInterpretar(Valor, out decimal valor))
        {
            Aviso.MostrarError("Escriba el valor del gasto, por ejemplo 95.000.");
            return;
        }

        if (Fecha is not DateTime fecha)
        {
            Aviso.MostrarError("Elija la fecha del gasto.");
            return;
        }

        var datos = new GastoEditado(
            EsFijo ? TipoGasto.Fijo : TipoGasto.Variable, Concepto, DateOnly.FromDateTime(fecha), valor, Proveedor, Contacto, Nota);
        if (GastoSeleccionado is { } gasto)
        {
            var editado = await servicio.EditarAsync(gasto.Id, datos);
            if (!editado.EsExitoso)
            {
                Aviso.MostrarError(editado.Error!);
                return;
            }

            await TerminarAsync("Gasto corregido.");
            return;
        }

        var creado = await servicio.CrearAsync(datos);
        if (!creado.EsExitoso)
        {
            Aviso.MostrarError(creado.Error!);
            return;
        }

        await TerminarAsync($"Gasto registrado: {Concepto.Trim()} por {FormatoMoneda.Formatear(valor)}.");
    }

    [RelayCommand]
    private async Task EliminarAsync()
    {
        if (GastoSeleccionado is not { } gasto
            || !await dialogos.ConfirmarAsync(
                "Eliminar gasto",
                $"¿Eliminar \"{gasto.Concepto}\" de {FormatoMoneda.Formatear(gasto.Valor)} del {gasto.Fecha:d}?",
                "Eliminar"))
        {
            return;
        }

        var resultado = await servicio.EliminarAsync(gasto.Id);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        await TerminarAsync("Gasto eliminado.");
    }

    [RelayCommand]
    private async Task CopiarFijosAsync()
    {
        var resultado = await servicio.CopiarFijosDelMesAnteriorAsync();
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarAdvertencia(resultado.Error!);
            return;
        }

        if (PeriodoSeleccionado?.Periodo != Periodo.EsteMes)
        {
            _cargado = false;
            PeriodoSeleccionado = Periodos.Opciones.First(p => p.Periodo == Periodo.EsteMes);
        }

        await TerminarAsync(resultado.Valor == 1
            ? "Se copió 1 gasto fijo. Revise los valores por si cambiaron este mes."
            : $"Se copiaron {resultado.Valor} gastos fijos. Revise los valores por si cambiaron este mes.");
    }

    private async Task TerminarAsync(string exito)
    {
        GastoSeleccionado = null;
        LimpiarFormulario();
        await CargarSugerenciasAsync();
        await BuscarAsync();
        Aviso.MostrarExito(exito);
    }

    private void LimpiarFormulario()
    {
        EsFijo = true;
        Concepto = string.Empty;
        Valor = string.Empty;
        Fecha = reloj.GetLocalNow().Date;
        Proveedor = string.Empty;
        Contacto = string.Empty;
        Nota = string.Empty;
    }

    private async Task CargarSugerenciasAsync()
    {
        Conceptos.Reemplazar(await servicio.ListarConceptosAsync());
        Proveedores.Reemplazar((await servicio.ListarProveedoresAsync()).Select(p => p.Nombre));
    }

    private async Task BuscarSiYaCargoAsync(bool soloRango = false)
    {
        if (_cargado && (!soloRango || EligeFechas))
        {
            await BuscarAsync();
        }
    }

    private async Task BuscarAsync()
    {
        int turno = _turnos.Pedir();
        var resultado = await servicio.BuscarAsync(FiltroActual());
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        MostrarGastos(resultado.Gastos);
        Total = FormatoMoneda.Formatear(resultado.Total);
        TotalFijos = FormatoMoneda.Formatear(resultado.TotalFijos);
        TotalVariables = FormatoMoneda.Formatear(resultado.TotalVariables);
        SinResultados = Gastos.Count == 0;
        _cargado = true;
    }

    private FiltroGastos FiltroActual()
    {
        var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().Date);
        var (desde, hasta) = Periodos.Resolver(
            PeriodoSeleccionado?.Periodo ?? Periodo.EsteMes,
            hoy,
            Desde is DateTime d ? DateOnly.FromDateTime(d) : null,
            Hasta is DateTime h ? DateOnly.FromDateTime(h) : null);
        return new FiltroGastos(Texto, TipoSeleccionado?.Tipo, desde, hasta);
    }

    private void MostrarGastos(IReadOnlyList<GastoResumen> gastos)
    {
        Guid? elegido = GastoSeleccionado?.Id;
        _recarga.Hacer(() =>
        {
            Gastos.Reemplazar(gastos);
            GastoSeleccionado = Gastos.FirstOrDefault(g => g.Id == elegido);
        });

        // El gasto que se corregía ya no entra en los filtros: sin esto, "Guardar" lo registraría como uno nuevo.
        if (elegido is not null && GastoSeleccionado is null)
        {
            LimpiarFormulario();
        }
    }
}
