using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Ventas;

// El contacto se guarda en la ficha del cliente: con un cliente guardado se ve siempre el suyo, y lo que se le cambie se
// descarta al cambiar el nombre.
public abstract partial class ClienteDeLaVentaViewModel : ObservableObject
{
    // Vuelve cada vez que el nombre deja de ser de un cliente guardado: al escribir uno nuevo, la lista lo completa y se
    // pasa por clientes guardados sin haberlos elegido.
    private string _contactoDeNuevo = string.Empty;

    public ObservableCollection<ClienteResumen> Clientes { get; } = [];

    [ObservableProperty]
    public partial string Cliente { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Contacto { get; set; } = string.Empty;

    protected bool CambioElContacto => Contacto != ContactoGuardado;

    protected bool PideBorrarContacto => string.IsNullOrWhiteSpace(Contacto) && ContactoGuardado.Length > 0;

    private ClienteResumen? Guardado =>
        Clientes.FirstOrDefault(c => EsElMismo(c.Nombre, Cliente));

    private string ContactoGuardado => Guardado?.Contacto ?? string.Empty;

    protected void EmpezarConCliente(string nombre)
    {
        _contactoDeNuevo = string.Empty;
        Cliente = nombre;
        ProponerContacto();
    }

    // Uno recién creado aún no está en la lista: se agrega sin su Id, que llega cuando la lista se vuelve a leer.
    protected void AnotarContactoGuardado(string? cliente, string? contacto)
    {
        if (string.IsNullOrWhiteSpace(cliente))
        {
            return;
        }

        var guardado = Clientes.FirstOrDefault(c => EsElMismo(c.Nombre, cliente)) ?? new ClienteResumen(Guid.Empty, cliente, null);
        if (guardado.Contacto != contacto)
        {
            string escrito = Contacto;
            ReemplazarClientes([.. Clientes.Where(c => c != guardado), guardado with { Contacto = contacto }]);
            Contacto = escrito;
        }
    }

    // La lista de la pantalla borra el nombre escrito al vaciarse: se guarda antes y se repone después. Si al cliente elegido
    // le cambiaron el nombre, se sigue por su Id: con el de antes se crearía otro cliente.
    protected void ReemplazarClientes(IEnumerable<ClienteResumen> clientes)
    {
        string cliente = Cliente;
        var elegido = Guardado?.Id;
        string? escrito = CambioElContacto ? Contacto : null;
        Clientes.Reemplazar(clientes);
        Cliente = Clientes.FirstOrDefault(c => c.Id == elegido) is { } actual && !EsElMismo(actual.Nombre, cliente)
            ? actual.Nombre
            : cliente;
        ProponerContacto();
        Contacto = escrito ?? Contacto;
    }

    partial void OnContactoChanged(string value)
    {
        if (Guardado is null)
        {
            _contactoDeNuevo = value;
        }
    }

    partial void OnClienteChanged(string value) => ProponerContacto();

    private static bool EsElMismo(string guardado, string? escrito) =>
        TextoDeBusqueda.Normalizar(guardado) == TextoDeBusqueda.Normalizar(escrito);

    private void ProponerContacto() => Contacto = Guardado is null ? _contactoDeNuevo : ContactoGuardado;
}
