using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Ventas.Vender;

// Quién compra y cómo paga la venta en curso.
public sealed partial class CobroViewModel : ObservableObject
{
    public const string FechaNoEntendida =
        "La fecha en que queda de pagar no se entendió. Escríbala como 15/01/2027, elíjala en el calendario o déjela vacía.";

    private const string SinAbono = "0";

    private decimal _total;

    // El contacto escrito a mano y el nombre que había en ese momento: es de esa persona, no de la siguiente.
    private string _contactoEscrito = string.Empty;
    private string _duenoDelContacto = string.Empty;
    private bool _proponiendoContacto;

    private bool _fechaNoEntendida;

    public ObservableCollection<CanalResumen> Canales { get; } = [];

    public ObservableCollection<OpcionDeLista> MetodosPago { get; } = [];

    public ObservableCollection<ClienteResumen> Clientes { get; } = [];

    [ObservableProperty]
    public partial string Cliente { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Contacto { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoMetodo), nameof(TextoCobrar))]
    public partial bool EsCredito { get; set; }

    [ObservableProperty]
    public partial CanalResumen? CanalSeleccionado { get; set; }

    [ObservableProperty]
    public partial OpcionDeLista? MetodoSeleccionado { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ComisionValor), nameof(Neto))]
    public partial bool AplicarComision { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ComisionValor), nameof(Neto))]
    public partial string Comision { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Saldo))]
    public partial string Abono { get; set; } = SinAbono;

    [ObservableProperty]
    public partial DateTime? FechaAcordada { get; set; }

    public string Total => FormatoMoneda.Formatear(_total);

    public string ComisionValor => FormatoMoneda.Formatear(CalcularComision());

    public string Neto => FormatoMoneda.Formatear(_total - CalcularComision());

    public string Saldo => FormatoMoneda.Formatear(
        Math.Max(0m, _total - (FormatoMoneda.TryInterpretar(Abono, out decimal abono) ? Math.Max(0m, abono) : 0m)));

    public string TextoMetodo => EsCredito ? "Abono con" : "Pago";

    public string TextoCobrar => EsCredito ? "Registrar crédito · F12" : $"Cobrar {Total} · F12";

    public void MostrarTotal(decimal total)
    {
        _total = total;
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(ComisionValor));
        OnPropertyChanged(nameof(Neto));
        OnPropertyChanged(nameof(Saldo));
        OnPropertyChanged(nameof(TextoCobrar));
    }

    // Se repite cada vez que se muestra la pantalla: en Ajustes o en Clientes pudieron cambiar. Las listas de la pantalla
    // sueltan lo elegido, y hasta el nombre del cliente, al vaciarse: por eso se guarda antes y se repone después.
    public void MostrarOpciones(OpcionesDeVenta opciones)
    {
        ArgumentNullException.ThrowIfNull(opciones);

        var canal = CanalSeleccionado?.Id;
        var metodo = MetodoSeleccionado?.Id;
        string cliente = Cliente;

        Canales.Reemplazar(opciones.Canales);
        MetodosPago.Reemplazar(opciones.MetodosPago);
        Clientes.Reemplazar(opciones.Clientes);

        CanalSeleccionado = Canales.FirstOrDefault(c => c.Id == canal) ?? Canales.FirstOrDefault();
        MetodoSeleccionado = MetodosPago.FirstOrDefault(m => m.Id == metodo) ?? MetodosPago.FirstOrDefault();
        Cliente = cliente;
        ProponerContacto();
    }

    // El campo de fecha borra lo que no entiende. Sin esto, el crédito se guardaría sin fecha y sin decir nada.
    public void AvisarFechaNoEntendida() => _fechaNoEntendida = true;

    public Resultado<NuevaVenta> Armar(IReadOnlyList<LineaVentaNueva> lineas)
    {
        if (CanalSeleccionado is null)
        {
            return Resultado.Fallo<NuevaVenta>("Elija el canal de venta.");
        }

        decimal porcentaje = 0m;
        if (AplicarComision && !TryLeerComision(out porcentaje))
        {
            return Resultado.Fallo<NuevaVenta>("Escriba el porcentaje de la comisión, por ejemplo 10 o 7,5.");
        }

        decimal abono = 0m;
        if (EsCredito && !string.IsNullOrWhiteSpace(Abono) && !FormatoMoneda.TryInterpretar(Abono, out abono))
        {
            return Resultado.Fallo<NuevaVenta>("Escriba el abono como un valor, por ejemplo 0 o 20.000.");
        }

        if (EsCredito && _fechaNoEntendida)
        {
            _fechaNoEntendida = false;
            return Resultado.Fallo<NuevaVenta>(FechaNoEntendida);
        }

        return Resultado.Exito(new NuevaVenta(
            Cliente,
            Contacto,
            CanalSeleccionado.Id,
            EsCredito,
            AplicarComision ? porcentaje : null,
            MetodoSeleccionado?.Id,
            abono,
            lineas,
            EsCredito && FechaAcordada is { } fecha ? DateOnly.FromDateTime(fecha) : null));
    }

    public void Limpiar()
    {
        _contactoEscrito = string.Empty;
        _duenoDelContacto = string.Empty;
        Cliente = string.Empty;
        ProponerContacto();
        EsCredito = false;
        AplicarComision = false;
        Comision = string.Empty;
        Abono = SinAbono;
        FechaAcordada = null;
        _fechaNoEntendida = false;
        CanalSeleccionado = Canales.FirstOrDefault();
        MetodoSeleccionado = MetodosPago.FirstOrDefault();
    }

    partial void OnFechaAcordadaChanged(DateTime? value) => _fechaNoEntendida = false;

    partial void OnContactoChanged(string value)
    {
        if (!_proponiendoContacto)
        {
            _contactoEscrito = value;
            _duenoDelContacto = Cliente;
        }
    }

    partial void OnClienteChanged(string value) => ProponerContacto();

    // El contacto queda guardado en el cliente de la venta: el de otra persona borraría el suyo.
    private void ProponerContacto()
    {
        _proponiendoContacto = true;
        Contacto = ContactoPara(TextoDeBusqueda.Normalizar(Cliente));
        _proponiendoContacto = false;
    }

    // Depende solo del nombre que se ve, no de los anteriores: al escribir uno nuevo la lista lo completa con los
    // guardados, y se pasa por ellos sin haberlos elegido.
    private string ContactoPara(string nombre)
    {
        string dueno = TextoDeBusqueda.Normalizar(_duenoDelContacto);
        string guardado = Guardado(nombre)?.Contacto ?? string.Empty;
        if (string.IsNullOrWhiteSpace(_contactoEscrito))
        {
            return guardado;
        }

        if (nombre == dueno)
        {
            return _contactoEscrito;
        }

        if (guardado.Length > 0)
        {
            return guardado;
        }

        // Escrito antes que el nombre, o con un nombre nuevo a medio escribir.
        bool esElMismo = dueno.Length == 0
            || (nombre.Length > 0
                && Guardado(dueno) is null
                && (nombre.StartsWith(dueno, StringComparison.Ordinal) || dueno.StartsWith(nombre, StringComparison.Ordinal)));
        return esElMismo ? _contactoEscrito : string.Empty;
    }

    private ClienteResumen? Guardado(string nombre) =>
        Clientes.FirstOrDefault(c => TextoDeBusqueda.Normalizar(c.Nombre) == nombre);

    private bool TryLeerComision(out decimal porcentaje) => FormatoPorcentaje.TryInterpretar(Comision, out porcentaje);

    private decimal CalcularComision() =>
        AplicarComision && TryLeerComision(out decimal porcentaje) && Percentage.EstaEnRango(porcentaje)
            ? Percentage.De(porcentaje).AplicarA(Money.De(_total)).Valor
            : 0m;
}
