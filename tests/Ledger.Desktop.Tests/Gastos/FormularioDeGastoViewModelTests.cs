using System.Globalization;
using Ledger.Application.Gastos;
using Ledger.Desktop.Gastos;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Gastos;
using static Ledger.Desktop.Tests.Gastos.GastosFalsos;

namespace Ledger.Desktop.Tests.Gastos;

public sealed class FormularioDeGastoViewModelTests
{
    private readonly GastosFalsos _servicio = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly RelojConCronometro _reloj = new();
    private readonly FormularioDeGastoViewModel _formulario;
    private readonly List<CampoDeGasto> _enfocados = [];
    private int _cambios;

    public FormularioDeGastoViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _formulario = new FormularioDeGastoViewModel(_servicio, _dialogos, _reloj);
        _formulario.CampoPorEnfocar += (_, campo) => _enfocados.Add(campo);
        _formulario.Cambio += (_, _) => _cambios++;
    }

    [Fact]
    public void Nuevo_EmpiezaVariableConLaFechaDeHoy()
    {
        _formulario.Titulo.ShouldBe("Nuevo gasto");
        _formulario.TextoDeGuardar.ShouldBe("Guardar gasto");
        _formulario.EsFijo.ShouldBeFalse();
        _formulario.Fecha.ShouldBe(new DateTime(2026, 12, 15));
        _formulario.HayCambios.ShouldBeFalse();
        _formulario.PuedeCancelar.ShouldBeFalse();
    }

    [Fact]
    public void AlOtroDia_ElFormularioEnBlancoTomaLaFechaNueva()
    {
        _formulario.DeCaja = true;
        _reloj.Ahora = _reloj.Ahora.AddDays(1);

        _formulario.ProponerLaFechaDeHoy();

        _formulario.Fecha.ShouldBe(new DateTime(2026, 12, 16));
        _formulario.DeCaja.ShouldBeTrue();
        _formulario.HayCambios.ShouldBeFalse();
    }

    // La ventana pudo quedar activa toda la noche, y entonces nada avisa que cambió el día.
    [Fact]
    public void AlOtroDia_EmpezarAEscribirTambienTomaLaFechaNueva()
    {
        _reloj.Ahora = _reloj.Ahora.AddDays(1);

        _formulario.Concepto = "B";

        _formulario.Fecha.ShouldBe(new DateTime(2026, 12, 16));
    }

    [Theory]
    [InlineData("fecha elegida")]
    [InlineData("ya hay algo escrito")]
    [InlineData("corrigiendo")]
    [InlineData("fijo propuesto")]
    public async Task AlOtroDia_LoQueLaPersonaPusoNoSeToca(string caso)
    {
        switch (caso)
        {
            case "fecha elegida":
                _formulario.Fecha = new DateTime(2026, 12, 14);
                _formulario.Fecha = new DateTime(2026, 12, 15);
                break;
            case "ya hay algo escrito":
                _formulario.Concepto = "Bolsas";
                break;
            case "corrigiendo":
                await _formulario.CorregirAsync(Variable("Luz", 15, 95_000m));
                break;
            default:
                await _formulario.ProponerAsync(Agua with { Fecha = new DateOnly(2026, 12, 15) });
                break;
        }

        _reloj.Ahora = _reloj.Ahora.AddDays(1);
        _formulario.ProponerLaFechaDeHoy();
        _formulario.Valor = "1.000";

        _formulario.Fecha.ShouldBe(new DateTime(2026, 12, 15));
    }

    [Fact]
    public async Task Guardar_Nuevo_EnviaLosDatosYQuedaListoParaOtro()
    {
        Escribir("Stickers", "12.500");
        _formulario.Proveedor = "Imprenta";
        _formulario.Nota = "Navidad";

        await GuardarAsync();

        _servicio.Creados.ShouldBe(
            [new GastoEditado(TipoGasto.Variable, "Stickers", new DateOnly(2026, 12, 15), 12_500m, "Imprenta", "Navidad", DeCaja: false)]);
        _formulario.Aviso.Mensaje.ShouldBe("Gasto registrado: Stickers por $\u00a012.500.");
        _formulario.Concepto.ShouldBeEmpty();
        _formulario.Valor.ShouldBeEmpty();
        _formulario.HayCambios.ShouldBeFalse();
        _enfocados.ShouldBe([CampoDeGasto.Concepto]);
        _cambios.ShouldBe(1);
    }

    [Theory]
    [InlineData("", "95.000", null, CampoDeGasto.Concepto, "Escriba el concepto del gasto, por ejemplo Arriendo o Bolsas.")]
    [InlineData("Luz", "abc", null, CampoDeGasto.Valor, "Escriba el valor del gasto, por ejemplo 95.000.")]
    [InlineData("Luz", "0", null, CampoDeGasto.Valor, "El valor del gasto debe ser mayor que cero.")]
    [InlineData("Luz", "1.000.000.000.000", null, CampoDeGasto.Valor, "El valor del gasto es demasiado grande. Revíselo.")]
    [InlineData("Luz", "95.000", 130, CampoDeGasto.Proveedor, null)]
    public async Task Guardar_ConUnDatoMal_LoDiceYLlevaElCursorAEse(
        string concepto, string valor, int? largoDelProveedor, CampoDeGasto campo, string? mensaje)
    {
        Escribir(concepto, valor);
        _formulario.Proveedor = new string('x', largoDelProveedor ?? 0);

        await GuardarAsync();

        _formulario.Aviso.EstaVisible.ShouldBeTrue();
        _formulario.Aviso.Mensaje.ShouldBe(mensaje ?? _formulario.Aviso.Mensaje);
        _enfocados.ShouldBe([campo]);
        _formulario.Valor.ShouldBe(valor);
        _servicio.Creados.ShouldBeEmpty();
    }

    [Fact]
    public async Task Guardar_SinFecha_LaPide()
    {
        Escribir("Luz", "95.000");
        _formulario.AvisarFechaNoEntendida();
        _formulario.Aviso.Mensaje.ShouldStartWith("La fecha no se entendió.");

        await GuardarAsync();

        _formulario.Aviso.Mensaje.ShouldBe("Elija la fecha del gasto.");
        _enfocados.ShouldBe([CampoDeGasto.Fecha]);
        _servicio.Creados.ShouldBeEmpty();
    }

    [Fact]
    public async Task Guardar_SiElServicioLoRechaza_ConservaLoEscrito()
    {
        Escribir("Luz", "95.000");
        _servicio.Error = "Ese gasto ya no existe.";

        await GuardarAsync();

        _formulario.Aviso.Mensaje.ShouldBe("Ese gasto ya no existe.");
        _formulario.Concepto.ShouldBe("Luz");
        _formulario.Ocupado.ShouldBeFalse();
        _enfocados.ShouldBe([CampoDeGasto.Guardar]);
        _cambios.ShouldBe(0);
    }

    [Fact]
    public async Task Guardar_DosVeces_CreaUno()
    {
        Escribir("Bolsas", "25.000");
        _servicio.Guardando = new TaskCompletionSource();

        var primera = GuardarAsync();
        _formulario.Ocupado.ShouldBeTrue();
        var segunda = GuardarAsync();
        _servicio.Guardando.SetResult();
        await Task.WhenAll(primera, segunda);

        _servicio.Creados.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Guardar_ConDobleClic_NoTapaElAvisoDeQueSeGuardo()
    {
        Escribir("Bolsas", "25.000");
        await GuardarAsync();
        _reloj.Pasado = TimeSpan.FromMilliseconds(400);
        await GuardarAsync();

        _formulario.Aviso.Mensaje.ShouldBe("Gasto registrado: Bolsas por $\u00a025.000.");

        _reloj.Pasado = TimeSpan.FromSeconds(2);
        await GuardarAsync();
        _formulario.Aviso.Mensaje.ShouldStartWith("Escriba el concepto");
    }

    [Fact]
    public async Task Corregir_CargaElGasto_YGuardarLoCorrige()
    {
        await _formulario.CorregirAsync(Bolsas);

        _formulario.Editando.ShouldBeTrue();
        _formulario.Titulo.ShouldBe("Corregir gasto");
        _formulario.EsFijo.ShouldBeFalse();
        (_formulario.Concepto, _formulario.Valor, _formulario.Proveedor).ShouldBe(("Bolsas", "25.000", "Empaques Rueda"));
        _formulario.Fecha.ShouldBe(new DateTime(2026, 12, 7));
        _formulario.HayCambios.ShouldBeFalse();

        _formulario.Valor = "27.000";
        _formulario.HayCambios.ShouldBeTrue();
        await GuardarAsync();

        var (id, datos) = _servicio.Editados.ShouldHaveSingleItem();
        id.ShouldBe(Bolsas.Id);
        datos.ShouldBe(new GastoEditado(
            TipoGasto.Variable, "Bolsas", new DateOnly(2026, 12, 7), 27_000m, "Empaques Rueda", string.Empty, DeCaja: false));
        _formulario.Aviso.Mensaje.ShouldBe("Gasto corregido.");
        _formulario.Editando.ShouldBeFalse();
        _servicio.Creados.ShouldBeEmpty();
    }

    [Fact]
    public async Task Corregir_UnoQueSalioDeLaCaja_LoConserva()
    {
        await _formulario.CorregirAsync(Bolsas with { DeCaja = true });

        _formulario.Valor = "27.000";
        await GuardarAsync();

        _servicio.Editados.ShouldHaveSingleItem().Datos.DeCaja.ShouldBeTrue();
    }

    [Fact]
    public async Task Proponer_LlenaUnGastoNuevoSinGuardarNada()
    {
        await _formulario.ProponerAsync(Agua);

        _formulario.Titulo.ShouldBe("Nuevo gasto");
        _formulario.EsFijo.ShouldBeTrue();
        (_formulario.Concepto, _formulario.Valor, _formulario.Proveedor, _formulario.Nota)
            .ShouldBe(("Agua", "62.000", "Acueducto", "Contrato 88"));
        _formulario.Fecha.ShouldBe(new DateTime(2026, 12, 14));
        _formulario.PuedeCancelar.ShouldBeTrue();
        _formulario.HayCambios.ShouldBeFalse();
        _enfocados.ShouldBe([CampoDeGasto.Valor]);
        _servicio.Creados.ShouldBeEmpty();
    }

    [Fact]
    public async Task Proponer_MientrasSeCorrigeOtro_CreaUnoNuevoYNoTocaElOtro()
    {
        await _formulario.CorregirAsync(Bolsas);

        await _formulario.ProponerAsync(Agua);
        _formulario.Editando.ShouldBeFalse();
        await GuardarAsync();

        _servicio.Creados.ShouldHaveSingleItem().Concepto.ShouldBe("Agua");
        _servicio.Editados.ShouldBeEmpty();
        _dialogos.Preguntas.ShouldBe(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ConCambiosSinGuardar_ProponerOCorregirPreguntan(bool descartar)
    {
        await _formulario.CorregirAsync(Bolsas);
        _formulario.Valor = "27.000";
        _dialogos.Confirmar = descartar;

        await _formulario.ProponerAsync(Agua);

        _dialogos.UltimoMensaje.ShouldNotBeNull().ShouldContain("\"Bolsas\"");
        (_formulario.Concepto, _formulario.Valor, _formulario.Editando)
            .ShouldBe(descartar ? ("Agua", "62.000", false) : ("Bolsas", "27.000", true));

        _formulario.Concepto = "Otra cosa";
        await _formulario.CorregirAsync(Arriendo);

        _dialogos.Preguntas.ShouldBe(2);
        _formulario.Concepto.ShouldBe(descartar ? "Arriendo" : "Otra cosa");
    }

    [Fact]
    public async Task TocarElMismoGasto_NiPreguntaNiBorraLoEscrito()
    {
        await _formulario.CorregirAsync(Bolsas);
        _formulario.Valor = "27.000";

        await _formulario.CorregirAsync(Bolsas);

        _dialogos.Preguntas.ShouldBe(0);
        _formulario.Valor.ShouldBe("27.000");
    }

    [Fact]
    public async Task MientrasSeGuarda_NoSeReemplazaLoEscrito()
    {
        Escribir("Stickers", "12.500");
        _servicio.Guardando = new TaskCompletionSource();
        var guardado = GuardarAsync();

        await _formulario.CorregirAsync(Bolsas);
        await _formulario.ProponerAsync(Agua);

        _formulario.Concepto.ShouldBe("Stickers");
        _dialogos.Preguntas.ShouldBe(0);
        _servicio.Guardando.SetResult();
        await guardado;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancelar_VuelveAUnoNuevo(bool corrigiendo)
    {
        await (corrigiendo ? _formulario.CorregirAsync(Bolsas) : _formulario.ProponerAsync(Agua));

        _formulario.CancelarCommand.Execute(null);

        _formulario.Titulo.ShouldBe("Nuevo gasto");
        _formulario.Concepto.ShouldBeEmpty();
        _formulario.EsFijo.ShouldBeFalse();
        _formulario.PuedeCancelar.ShouldBeFalse();
        _enfocados[^1].ShouldBe(CampoDeGasto.Concepto);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Eliminar_ConfirmaConElGastoExacto(bool confirmar)
    {
        await _formulario.CorregirAsync(Bolsas);
        _dialogos.Confirmar = confirmar;

        await _formulario.EliminarCommand.ExecuteAsync(null);

        _dialogos.UltimoMensaje.ShouldBe("¿Eliminar \"Bolsas\" de $ 25.000 del 7/12/2026?");
        _servicio.Eliminados.ShouldBe(confirmar ? [Bolsas.Id] : []);
        _formulario.Editando.ShouldBe(!confirmar);
        _cambios.ShouldBe(confirmar ? 1 : 0);
        if (confirmar)
        {
            _formulario.Aviso.Mensaje.ShouldBe("Gasto eliminado.");
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task ElQueYaNoEstaEnLaLista_SeSuelta_SalvoQueTengaAlgoSinGuardar(bool conCambios, bool sigue)
    {
        await _formulario.CorregirAsync(Bolsas);
        if (conCambios)
        {
            _formulario.Valor = "27.000";
        }

        _formulario.Refrescar([Arriendo, Bolsas]);
        _formulario.Editando.ShouldBeTrue();
        _formulario.Refrescar([Arriendo]);

        _formulario.Editando.ShouldBe(sigue);
        _formulario.Concepto.ShouldBe(sigue ? "Bolsas" : string.Empty);
    }

    [Fact]
    public async Task AlVolverAEscribir_SeQuitaElAviso()
    {
        await GuardarAsync();
        _formulario.Aviso.EstaVisible.ShouldBeTrue();

        _formulario.Concepto = "L";

        _formulario.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task Sugerencias_NoBorranLoEscrito()
    {
        Escribir("Bol", "1");
        _formulario.Proveedor = "Emp";
        _formulario.Conceptos.CollectionChanged += (_, _) => _formulario.Concepto = string.Empty;
        _formulario.Proveedores.CollectionChanged += (_, _) => _formulario.Proveedor = string.Empty;

        await _formulario.CargarSugerenciasAsync();

        _formulario.Conceptos.ShouldBe(["Arriendo", "Bolsas", "Internet", "Publicidad"]);
        _formulario.Proveedores.ShouldBe(["Empaques Rueda"]);
        (_formulario.Concepto, _formulario.Proveedor).ShouldBe(("Bol", "Emp"));
    }

    private void Escribir(string concepto, string valor) => (_formulario.Concepto, _formulario.Valor) = (concepto, valor);

    private Task GuardarAsync() => _formulario.GuardarCommand.ExecuteAsync(null);
}
