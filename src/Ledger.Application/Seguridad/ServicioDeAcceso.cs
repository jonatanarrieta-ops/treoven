using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Ledger.Domain.Seguridad;

namespace Ledger.Application.Seguridad;

public sealed class ServicioDeAcceso(
    IAccesoRepository repositorio,
    IProtectorDeSecretos protector,
    IGeneradorDeCodigos generador,
    TimeProvider reloj) : IServicioDeAcceso
{
    private const string ContrasenaIncorrecta = "La contraseña no es correcta.";
    private const string CodigoIncorrecto = "El código de recuperación no es correcto.";
    private const string YaConfigurado = "El acceso ya está configurado.";

    public async Task<EstadoDeAcceso> ObtenerEstadoAsync(CancellationToken cancellationToken = default) =>
        await repositorio.ExisteAsync(cancellationToken)
            ? EstadoDeAcceso.RequiereContrasena
            : EstadoDeAcceso.RequierePrimerUso;

    public async Task<Resultado<string>> ConfigurarPrimerUsoAsync(
        string? nombreNegocio, string? contrasena, string? confirmacion, CancellationToken cancellationToken = default)
    {
        if (await repositorio.ExisteAsync(cancellationToken))
        {
            return Resultado.Fallo<string>(YaConfigurado);
        }

        var configuracion = ConfiguracionNegocio.Crear(nombreNegocio);
        if (!configuracion.EsExitoso)
        {
            return Resultado.Fallo<string>(configuracion.Error!);
        }

        var politica = PoliticaDeContrasena.Validar(contrasena, confirmacion);
        if (!politica.EsExitoso)
        {
            return Resultado.Fallo<string>(politica.Error!);
        }

        var contrasenaProtegida = await protector.ProtegerAsync(contrasena!, cancellationToken);
        var (codigo, codigoProtegido) = await CrearCodigoRecuperacionAsync(cancellationToken);

        var acceso = new Acceso(contrasenaProtegida, codigoProtegido, Ahora());
        await repositorio.CrearPrimerUsoAsync(acceso, configuracion.Valor, cancellationToken);

        return Resultado.Exito(codigo);
    }

    public async Task<Resultado> IniciarSesionAsync(string? contrasena, CancellationToken cancellationToken = default)
    {
        var acceso = await ObtenerAccesoAsync(cancellationToken);
        return await ContrasenaEsCorrectaAsync(contrasena, acceso, cancellationToken)
            ? Resultado.Exito()
            : Resultado.Fallo(ContrasenaIncorrecta);
    }

    public async Task<Resultado> CambiarContrasenaAsync(
        string? actual, string? nueva, string? confirmacion, CancellationToken cancellationToken = default)
    {
        var acceso = await ObtenerAccesoAsync(cancellationToken);
        if (!await ContrasenaEsCorrectaAsync(actual, acceso, cancellationToken))
        {
            return Resultado.Fallo("La contraseña actual no es correcta.");
        }

        var politica = PoliticaDeContrasena.Validar(nueva, confirmacion);
        if (!politica.EsExitoso)
        {
            return politica;
        }

        acceso.CambiarContrasena(await protector.ProtegerAsync(nueva!, cancellationToken), Ahora());
        await repositorio.ActualizarAsync(acceso, cancellationToken);
        return Resultado.Exito();
    }

    public async Task<Resultado<string>> RecuperarAccesoAsync(
        string? codigo, string? nueva, string? confirmacion, CancellationToken cancellationToken = default)
    {
        var acceso = await ObtenerAccesoAsync(cancellationToken);
        string codigoNormalizado = CodigoRecuperacion.Normalizar(codigo);
        if (codigoNormalizado.Length != CodigoRecuperacion.Longitud
            || !await protector.VerificarAsync(codigoNormalizado, acceso.CodigoRecuperacion, cancellationToken))
        {
            return Resultado.Fallo<string>(CodigoIncorrecto);
        }

        var politica = PoliticaDeContrasena.Validar(nueva, confirmacion);
        if (!politica.EsExitoso)
        {
            return Resultado.Fallo<string>(politica.Error!);
        }

        acceso.CambiarContrasena(await protector.ProtegerAsync(nueva!, cancellationToken), Ahora());
        var (codigoNuevo, codigoProtegido) = await CrearCodigoRecuperacionAsync(cancellationToken);
        acceso.CambiarCodigoRecuperacion(codigoProtegido, Ahora());
        await repositorio.ActualizarAsync(acceso, cancellationToken);

        return Resultado.Exito(codigoNuevo);
    }

    public async Task<Resultado<string>> GenerarNuevoCodigoAsync(
        string? contrasena, CancellationToken cancellationToken = default)
    {
        var acceso = await ObtenerAccesoAsync(cancellationToken);
        if (!await ContrasenaEsCorrectaAsync(contrasena, acceso, cancellationToken))
        {
            return Resultado.Fallo<string>(ContrasenaIncorrecta);
        }

        var (codigo, codigoProtegido) = await CrearCodigoRecuperacionAsync(cancellationToken);
        acceso.CambiarCodigoRecuperacion(codigoProtegido, Ahora());
        await repositorio.ActualizarAsync(acceso, cancellationToken);

        return Resultado.Exito(codigo);
    }

    private async Task<Acceso> ObtenerAccesoAsync(CancellationToken cancellationToken) =>
        await repositorio.ObtenerAsync(cancellationToken)
        ?? throw new InvalidOperationException("El acceso no está configurado: falta el primer uso.");

    private async Task<bool> ContrasenaEsCorrectaAsync(
        string? contrasena, Acceso acceso, CancellationToken cancellationToken) =>
        !string.IsNullOrEmpty(contrasena)
        && await protector.VerificarAsync(contrasena, acceso.Contrasena, cancellationToken);

    private async Task<(string Codigo, SecretoProtegido Protegido)> CrearCodigoRecuperacionAsync(
        CancellationToken cancellationToken)
    {
        string simbolos = generador.GenerarCodigoRecuperacion();
        var protegido = await protector.ProtegerAsync(simbolos, cancellationToken);
        return (CodigoRecuperacion.Formatear(simbolos), protegido);
    }

    private DateTime Ahora() => reloj.GetLocalNow().DateTime;
}
