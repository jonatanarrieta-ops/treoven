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
    // El contacto escrito a mano y el nombre que había en ese momento: es de esa persona, no de la siguiente.
    private string _contactoEscrito = string.Empty;
    private string _duenoDelContacto = string.Empty;
    private bool _proponiendoContacto;

    public ObservableCollection<ClienteResumen> Clientes { get; } = [];

    [ObservableProperty]
    public partial string Cliente { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Contacto { get; set; } = string.Empty;

    protected void EmpezarConCliente(string nombre, string contacto)
    {
        _contactoEscrito = contacto;
        _duenoDelContacto = nombre;
        Cliente = nombre;
        ProponerContacto();
    }

    // La lista de la pantalla borra hasta el nombre escrito al vaciarse: por eso se guarda antes y se repone después.
    protected void ReemplazarClientes(IEnumerable<ClienteResumen> clientes)
    {
        string cliente = Cliente;
        Clientes.Reemplazar(clientes);
        Cliente = cliente;
        ProponerContacto();
    }

    partial void OnContactoChanged(string value)
    {
        if (!_proponiendoContacto)
        {
            _contactoEscrito = value;
            _duenoDelContacto = Cliente;
        }
    }

    partial void OnClienteChanged(string value) => ProponerContacto();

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
        var cliente = Guardado(nombre);
        string guardado = cliente?.Contacto ?? string.Empty;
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

        // Escrito antes que el nombre, o con un nombre nuevo a medio escribir. Un cliente guardado sin contacto es otra
        // persona, aunque su nombre empiece igual.
        bool esElMismo = dueno.Length == 0
            || (nombre.Length > 0
                && cliente is null
                && Guardado(dueno) is null
                && (nombre.StartsWith(dueno, StringComparison.Ordinal) || dueno.StartsWith(nombre, StringComparison.Ordinal)));
        return esElMismo ? _contactoEscrito : string.Empty;
    }

    private ClienteResumen? Guardado(string nombre) =>
        Clientes.FirstOrDefault(c => TextoDeBusqueda.Normalizar(c.Nombre) == nombre);
}
