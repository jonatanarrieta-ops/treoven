using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Ventas;

// El nombre y el contacto de quien compra, al vender y al corregir una venta. El contacto se guarda en la ficha del
// cliente: el de otra persona borraría el suyo.
public abstract partial class ClienteDeLaVentaViewModel : ObservableObject
{
    // Lo último que se escribió en el contacto, aunque fuera para dejarlo vacío, y de quién es. Nulo: nadie lo ha tocado.
    private string? _contactoEscrito;
    private string _duenoDelContacto = string.Empty;
    private bool _escritoAntesDelNombre;
    private bool _proponiendoContacto;

    // El cliente con el que se empezó. Su contacto vale más que el de la lista hasta que esta se vuelva a leer.
    private (string Nombre, string Contacto)? _inicial;

    public ObservableCollection<ClienteResumen> Clientes { get; } = [];

    [ObservableProperty]
    public partial string Cliente { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Contacto { get; set; } = string.Empty;

    // El contacto que se ve lo escribió quien usa el programa: no es el que se le propuso.
    protected bool ContactoEsEscrito => _contactoEscrito is not null && Contacto == _contactoEscrito;

    // Quien lo borró vio el contacto guardado de este cliente. Borrar el de uno no borra el del siguiente.
    protected bool PideBorrarContacto =>
        EsElDueno && string.IsNullOrWhiteSpace(_contactoEscrito) && ContactoGuardado(NombreNormalizado).Length > 0;

    private string NombreNormalizado => TextoDeBusqueda.Normalizar(Cliente);

    private bool EsElDueno => _contactoEscrito is not null && NombreNormalizado == _duenoDelContacto;

    protected void EmpezarConCliente(string nombre, string contacto)
    {
        _contactoEscrito = null;
        _duenoDelContacto = string.Empty;
        _escritoAntesDelNombre = false;
        _inicial = (TextoDeBusqueda.Normalizar(nombre), contacto);
        Cliente = nombre;
        ProponerContacto();
    }

    // La lista de la pantalla borra hasta el nombre escrito al vaciarse: por eso se guarda antes y se repone después.
    protected void ReemplazarClientes(IEnumerable<ClienteResumen> clientes)
    {
        string cliente = Cliente;
        Clientes.Reemplazar(clientes);
        _inicial = null;
        Cliente = cliente;
        ProponerContacto();
    }

    partial void OnContactoChanged(string value)
    {
        if (!_proponiendoContacto)
        {
            _contactoEscrito = value;
            _duenoDelContacto = NombreNormalizado;
            _escritoAntesDelNombre = _duenoDelContacto.Length == 0;
        }
    }

    partial void OnClienteChanged(string value) => ProponerContacto();

    private void ProponerContacto()
    {
        string nombre = NombreNormalizado;

        // Escrito antes que el nombre: es del primer cliente guardado que se elige.
        if (_escritoAntesDelNombre && _duenoDelContacto.Length == 0 && Guardado(nombre) is not null)
        {
            _duenoDelContacto = string.IsNullOrWhiteSpace(_contactoEscrito) ? string.Empty : nombre;
        }

        _proponiendoContacto = true;
        Contacto = ContactoPara(nombre);
        _proponiendoContacto = false;
    }

    // Al escribir un nombre nuevo la lista lo completa con los guardados, y se pasa por ellos sin haberlos elegido: el
    // contacto escrito no se pierde, vuelve cuando el nombre vuelve a ser de su dueño.
    private string ContactoPara(string nombre)
    {
        if (_contactoEscrito is null)
        {
            return ContactoGuardado(nombre);
        }

        if (nombre == _duenoDelContacto)
        {
            return _contactoEscrito;
        }

        return !string.IsNullOrWhiteSpace(_contactoEscrito) && Guardado(nombre) is null && EsElDuenoAMedioEscribir(nombre)
            ? _contactoEscrito
            : ContactoGuardado(nombre);
    }

    // Un cliente guardado es otra persona, aunque su nombre empiece igual.
    private bool EsElDuenoAMedioEscribir(string nombre)
    {
        if (nombre.Length == 0)
        {
            return false;
        }

        if (_escritoAntesDelNombre)
        {
            // Lo que completa la lista empieza al menos por la misma letra que se escribió.
            return _duenoDelContacto.Length == 0 || nombre[0] == _duenoDelContacto[0];
        }

        return _duenoDelContacto.Length > 0
            && Guardado(_duenoDelContacto) is null
            && (nombre.StartsWith(_duenoDelContacto, StringComparison.Ordinal)
                || _duenoDelContacto.StartsWith(nombre, StringComparison.Ordinal));
    }

    private string ContactoGuardado(string nombre) =>
        _inicial is { } inicial && inicial.Nombre == nombre ? inicial.Contacto : Guardado(nombre)?.Contacto ?? string.Empty;

    private ClienteResumen? Guardado(string nombre) =>
        Clientes.FirstOrDefault(c => TextoDeBusqueda.Normalizar(c.Nombre) == nombre);
}
