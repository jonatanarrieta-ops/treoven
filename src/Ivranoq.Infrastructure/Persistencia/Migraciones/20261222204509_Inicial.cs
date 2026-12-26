using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Ivranoq.Infrastructure.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Acceso",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "TEXT", nullable: false),
                    FechaUltimoCambio = table.Column<DateTime>(type: "TEXT", nullable: false),
                    HashCodigoRecuperacion = table.Column<byte[]>(type: "BLOB", nullable: false),
                    IteracionesCodigoRecuperacion = table.Column<int>(type: "INTEGER", nullable: false),
                    SalCodigoRecuperacion = table.Column<byte[]>(type: "BLOB", nullable: false),
                    HashContrasena = table.Column<byte[]>(type: "BLOB", nullable: false),
                    IteracionesContrasena = table.Column<int>(type: "INTEGER", nullable: false),
                    SalContrasena = table.Column<byte[]>(type: "BLOB", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Acceso", x => x.Id);
                    table.CheckConstraint("CK_Acceso_FilaUnica", "\"Id\" = '019B4000-0000-7000-8000-000000000101'");
                });

            migrationBuilder.CreateTable(
                name: "BalanceGuardado",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Desde = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Hasta = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    FechaGuardado = table.Column<DateTime>(type: "TEXT", nullable: false),
                    VentasBrutasCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    ComisionesCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    CostoVendidoCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    GastosFijosCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    GastosVariablesCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    ComprasCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    DineroRecibidoCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    PorCobrarCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    UnidadesEnStock = table.Column<int>(type: "INTEGER", nullable: false),
                    InventarioACostoCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    InventarioAPrecioDeVentaCentavos = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BalanceGuardado", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CajaDiaria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Dia = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    BaseCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    Abierta = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Cerrada = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ContadoCentavos = table.Column<long>(type: "INTEGER", nullable: true),
                    Nota = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    CierreBaseCentavos = table.Column<long>(type: "INTEGER", nullable: true),
                    CierreVentasCentavos = table.Column<long>(type: "INTEGER", nullable: true),
                    CierreAbonosCentavos = table.Column<long>(type: "INTEGER", nullable: true),
                    CierreGastosCentavos = table.Column<long>(type: "INTEGER", nullable: true),
                    CierreEntradasCentavos = table.Column<long>(type: "INTEGER", nullable: true),
                    CierreRetirosCentavos = table.Column<long>(type: "INTEGER", nullable: true),
                    CierreDevolucionesCentavos = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CajaDiaria", x => x.Id);
                    table.CheckConstraint("CK_CajaDiaria_Base", "\"BaseCentavos\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "CanalVenta",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    EsVirtual = table.Column<bool>(type: "INTEGER", nullable: false),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false, collation: "NOCASE"),
                    Activo = table.Column<bool>(type: "INTEGER", nullable: false),
                    Orden = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CanalVenta", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Categoria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false, collation: "NOCASE"),
                    Activo = table.Column<bool>(type: "INTEGER", nullable: false),
                    Orden = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categoria", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Cliente",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    NombreBusqueda = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Contacto = table.Column<string>(type: "TEXT", maxLength: 120, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cliente", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConfiguracionNegocio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NombreNegocio = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Documento = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    Telefono = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    Direccion = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    MensajeDelRecibo = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    FormatoDelRecibo = table.Column<int>(type: "INTEGER", nullable: false),
                    Paleta = table.Column<int>(type: "INTEGER", nullable: false),
                    AsistenteCompletado = table.Column<bool>(type: "INTEGER", nullable: false),
                    Logo = table.Column<string>(type: "TEXT", maxLength: 80, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionNegocio", x => x.Id);
                    table.CheckConstraint("CK_ConfiguracionNegocio_FilaUnica", "\"Id\" = '019B4000-0000-7000-8000-000000000102'");
                    table.CheckConstraint("CK_ConfiguracionNegocio_FormatoDelRecibo", "FormatoDelRecibo IN (1, 2)");
                });

            migrationBuilder.CreateTable(
                name: "MetodoPago",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    EsEfectivo = table.Column<bool>(type: "INTEGER", nullable: false),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false, collation: "NOCASE"),
                    Activo = table.Column<bool>(type: "INTEGER", nullable: false),
                    Orden = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetodoPago", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Proveedor",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    NombreBusqueda = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Contacto = table.Column<string>(type: "TEXT", maxLength: 120, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Proveedor", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MovimientoDeCaja",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CajaId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Tipo = table.Column<int>(type: "INTEGER", nullable: false),
                    ValorCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    Motivo = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Momento = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientoDeCaja", x => x.Id);
                    table.CheckConstraint("CK_MovimientoDeCaja_Tipo", "\"Tipo\" IN (1, 2)");
                    table.CheckConstraint("CK_MovimientoDeCaja_Valor", "\"ValorCentavos\" > 0");
                    table.ForeignKey(
                        name: "FK_MovimientoDeCaja_CajaDiaria_CajaId",
                        column: x => x.CajaId,
                        principalTable: "CajaDiaria",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Producto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    NombreBusqueda = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    CategoriaId = table.Column<Guid>(type: "TEXT", nullable: true),
                    PrecioVentaCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    StockMinimo = table.Column<int>(type: "INTEGER", nullable: true),
                    ImagenId = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    Activo = table.Column<bool>(type: "INTEGER", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "TEXT", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Producto", x => x.Id);
                    table.CheckConstraint("CK_Producto_Precios", "\"PrecioVentaCentavos\" >= 0");
                    table.ForeignKey(
                        name: "FK_Producto_Categoria_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categoria",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Venta",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Numero = table.Column<int>(type: "INTEGER", nullable: false),
                    Fecha = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ClienteId = table.Column<Guid>(type: "TEXT", nullable: true),
                    CanalVentaId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Condicion = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalBrutoCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    PorcentajeComisionPuntosBasicos = table.Column<int>(type: "INTEGER", nullable: false),
                    ComisionCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    SaldoCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    FechaAcordada = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Anulada = table.Column<bool>(type: "INTEGER", nullable: false),
                    FechaAnulacion = table.Column<DateTime>(type: "TEXT", nullable: true),
                    MotivoAnulacion = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Venta", x => x.Id);
                    table.CheckConstraint("CK_Venta_Condicion", "\"Condicion\" IN (1, 2)");
                    table.CheckConstraint("CK_Venta_Montos", "\"TotalBrutoCentavos\" >= 0 AND \"ComisionCentavos\" >= 0");
                    table.CheckConstraint("CK_Venta_Numero", "\"Numero\" > 0");
                    table.CheckConstraint("CK_Venta_Saldo", "\"SaldoCentavos\" >= 0 AND \"SaldoCentavos\" <= \"TotalBrutoCentavos\"");
                    table.ForeignKey(
                        name: "FK_Venta_CanalVenta_CanalVentaId",
                        column: x => x.CanalVentaId,
                        principalTable: "CanalVenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Venta_Cliente_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Cliente",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Compra",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Numero = table.Column<int>(type: "INTEGER", nullable: false),
                    ProveedorId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Nota = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    CargosAdicionalesCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    FechaRegistro = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Anulada = table.Column<bool>(type: "INTEGER", nullable: false),
                    FechaAnulacion = table.Column<DateTime>(type: "TEXT", nullable: true),
                    MotivoAnulacion = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Compra", x => x.Id);
                    table.CheckConstraint("CK_Compra_Cargos", "\"CargosAdicionalesCentavos\" >= 0");
                    table.CheckConstraint("CK_Compra_Numero", "\"Numero\" > 0");
                    table.ForeignKey(
                        name: "FK_Compra_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedor",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Gasto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Tipo = table.Column<int>(type: "INTEGER", nullable: false),
                    Concepto = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Fecha = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Registrado = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ValorCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    ProveedorId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Nota = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    DeCaja = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gasto", x => x.Id);
                    table.CheckConstraint("CK_Gasto_Tipo", "\"Tipo\" IN (1, 2)");
                    table.CheckConstraint("CK_Gasto_Valor", "\"ValorCentavos\" > 0");
                    table.ForeignKey(
                        name: "FK_Gasto_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedor",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Presentacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProductoId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Codigo = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true, collation: "NOCASE"),
                    Talla = table.Column<string>(type: "TEXT", nullable: true),
                    Color = table.Column<string>(type: "TEXT", nullable: true),
                    StockActual = table.Column<int>(type: "INTEGER", nullable: false),
                    CostoCentavos = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Presentacion", x => x.Id);
                    table.CheckConstraint("CK_Presentacion_Costo", "\"CostoCentavos\" >= 0");
                    table.CheckConstraint("CK_Presentacion_StockActual", "\"StockActual\" >= 0");
                    table.ForeignKey(
                        name: "FK_Presentacion_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Pago",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    VentaId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Fecha = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Registrado = table.Column<DateTime>(type: "TEXT", nullable: false),
                    MontoCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    MetodoPagoId = table.Column<Guid>(type: "TEXT", nullable: false),
                    EnEfectivo = table.Column<bool>(type: "INTEGER", nullable: false),
                    Nota = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Anulado = table.Column<bool>(type: "INTEGER", nullable: false),
                    FechaAnulacion = table.Column<DateTime>(type: "TEXT", nullable: true),
                    MotivoAnulacion = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pago", x => x.Id);
                    table.CheckConstraint("CK_Pago_Monto", "\"MontoCentavos\" > 0");
                    table.ForeignKey(
                        name: "FK_Pago_MetodoPago_MetodoPagoId",
                        column: x => x.MetodoPagoId,
                        principalTable: "MetodoPago",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Pago_Venta_VentaId",
                        column: x => x.VentaId,
                        principalTable: "Venta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompraLinea",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CompraId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PresentacionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Cantidad = table.Column<int>(type: "INTEGER", nullable: false),
                    CostoUnitarioCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    CostoUnitarioFinalCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    CostoAnteriorCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    CostoResultanteCentavos = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompraLinea", x => x.Id);
                    table.CheckConstraint("CK_CompraLinea_Cantidad", "\"Cantidad\" > 0");
                    table.CheckConstraint("CK_CompraLinea_Costos", "\"CostoUnitarioCentavos\" >= 0 AND \"CostoUnitarioFinalCentavos\" >= 0");
                    table.ForeignKey(
                        name: "FK_CompraLinea_Compra_CompraId",
                        column: x => x.CompraId,
                        principalTable: "Compra",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompraLinea_Presentacion_PresentacionId",
                        column: x => x.PresentacionId,
                        principalTable: "Presentacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MovimientoInventario",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PresentacionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    CompraId = table.Column<Guid>(type: "TEXT", nullable: true),
                    VentaId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Tipo = table.Column<int>(type: "INTEGER", nullable: false),
                    Cantidad = table.Column<int>(type: "INTEGER", nullable: false),
                    CostoUnitarioCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    StockResultante = table.Column<int>(type: "INTEGER", nullable: false),
                    CostoPromedioResultanteCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    Fecha = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Motivo = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientoInventario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovimientoInventario_Compra_CompraId",
                        column: x => x.CompraId,
                        principalTable: "Compra",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientoInventario_Presentacion_PresentacionId",
                        column: x => x.PresentacionId,
                        principalTable: "Presentacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientoInventario_Venta_VentaId",
                        column: x => x.VentaId,
                        principalTable: "Venta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VentaLinea",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    VentaId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PresentacionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    NombreProducto = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Cantidad = table.Column<int>(type: "INTEGER", nullable: false),
                    PrecioUnitarioCentavos = table.Column<long>(type: "INTEGER", nullable: false),
                    CostoUnitarioCentavos = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VentaLinea", x => x.Id);
                    table.CheckConstraint("CK_VentaLinea_Cantidad", "\"Cantidad\" > 0");
                    table.CheckConstraint("CK_VentaLinea_Precios", "\"PrecioUnitarioCentavos\" >= 0 AND \"CostoUnitarioCentavos\" >= 0");
                    table.ForeignKey(
                        name: "FK_VentaLinea_Presentacion_PresentacionId",
                        column: x => x.PresentacionId,
                        principalTable: "Presentacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VentaLinea_Venta_VentaId",
                        column: x => x.VentaId,
                        principalTable: "Venta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "CanalVenta",
                columns: new[] { "Id", "Activo", "EsVirtual", "Nombre", "Orden" },
                values: new object[,]
                {
                    { new Guid("019b4000-0000-7000-8000-000000000011"), true, false, "Tienda", 1 },
                    { new Guid("019b4000-0000-7000-8000-000000000012"), true, true, "WhatsApp", 2 },
                    { new Guid("019b4000-0000-7000-8000-000000000013"), true, true, "Redes sociales", 3 }
                });

            migrationBuilder.InsertData(
                table: "MetodoPago",
                columns: new[] { "Id", "Activo", "EsEfectivo", "Nombre", "Orden" },
                values: new object[,]
                {
                    { new Guid("019b4000-0000-7000-8000-000000000001"), true, true, "Efectivo", 1 },
                    { new Guid("019b4000-0000-7000-8000-000000000002"), true, false, "Nequi", 2 },
                    { new Guid("019b4000-0000-7000-8000-000000000003"), true, false, "Daviplata", 3 },
                    { new Guid("019b4000-0000-7000-8000-000000000004"), true, false, "Transferencia", 4 },
                    { new Guid("019b4000-0000-7000-8000-000000000005"), true, false, "Tarjeta", 5 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_BalanceGuardado_Desde_Hasta",
                table: "BalanceGuardado",
                columns: new[] { "Desde", "Hasta" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CajaDiaria_Dia",
                table: "CajaDiaria",
                column: "Dia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CanalVenta_Nombre",
                table: "CanalVenta",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Categoria_Nombre",
                table: "Categoria",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cliente_NombreBusqueda",
                table: "Cliente",
                column: "NombreBusqueda",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Compra_Fecha",
                table: "Compra",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_Compra_Numero",
                table: "Compra",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Compra_ProveedorId",
                table: "Compra",
                column: "ProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_CompraLinea_CompraId",
                table: "CompraLinea",
                column: "CompraId");

            migrationBuilder.CreateIndex(
                name: "IX_CompraLinea_PresentacionId",
                table: "CompraLinea",
                column: "PresentacionId");

            migrationBuilder.CreateIndex(
                name: "IX_Gasto_Fecha_Tipo",
                table: "Gasto",
                columns: new[] { "Fecha", "Tipo" });

            migrationBuilder.CreateIndex(
                name: "IX_Gasto_ProveedorId",
                table: "Gasto",
                column: "ProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_Gasto_Registrado",
                table: "Gasto",
                column: "Registrado");

            migrationBuilder.CreateIndex(
                name: "IX_MetodoPago_Nombre",
                table: "MetodoPago",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoDeCaja_CajaId",
                table: "MovimientoDeCaja",
                column: "CajaId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoInventario_CompraId",
                table: "MovimientoInventario",
                column: "CompraId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoInventario_PresentacionId_Fecha",
                table: "MovimientoInventario",
                columns: new[] { "PresentacionId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoInventario_VentaId",
                table: "MovimientoInventario",
                column: "VentaId");

            migrationBuilder.CreateIndex(
                name: "IX_Pago_Fecha",
                table: "Pago",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_Pago_MetodoPagoId",
                table: "Pago",
                column: "MetodoPagoId");

            migrationBuilder.CreateIndex(
                name: "IX_Pago_Registrado",
                table: "Pago",
                column: "Registrado");

            migrationBuilder.CreateIndex(
                name: "IX_Pago_VentaId",
                table: "Pago",
                column: "VentaId");

            migrationBuilder.CreateIndex(
                name: "IX_Presentacion_Codigo",
                table: "Presentacion",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Presentacion_ProductoId",
                table: "Presentacion",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_Producto_Activo",
                table: "Producto",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Producto_CategoriaId",
                table: "Producto",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Producto_NombreBusqueda",
                table: "Producto",
                column: "NombreBusqueda");

            migrationBuilder.CreateIndex(
                name: "IX_Proveedor_NombreBusqueda",
                table: "Proveedor",
                column: "NombreBusqueda",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Venta_CanalVentaId",
                table: "Venta",
                column: "CanalVentaId");

            migrationBuilder.CreateIndex(
                name: "IX_Venta_ClienteId",
                table: "Venta",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_Venta_Fecha",
                table: "Venta",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_Venta_Numero",
                table: "Venta",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VentaLinea_PresentacionId",
                table: "VentaLinea",
                column: "PresentacionId");

            migrationBuilder.CreateIndex(
                name: "IX_VentaLinea_VentaId",
                table: "VentaLinea",
                column: "VentaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Acceso");

            migrationBuilder.DropTable(
                name: "BalanceGuardado");

            migrationBuilder.DropTable(
                name: "CompraLinea");

            migrationBuilder.DropTable(
                name: "ConfiguracionNegocio");

            migrationBuilder.DropTable(
                name: "Gasto");

            migrationBuilder.DropTable(
                name: "MovimientoDeCaja");

            migrationBuilder.DropTable(
                name: "MovimientoInventario");

            migrationBuilder.DropTable(
                name: "Pago");

            migrationBuilder.DropTable(
                name: "VentaLinea");

            migrationBuilder.DropTable(
                name: "CajaDiaria");

            migrationBuilder.DropTable(
                name: "Compra");

            migrationBuilder.DropTable(
                name: "MetodoPago");

            migrationBuilder.DropTable(
                name: "Presentacion");

            migrationBuilder.DropTable(
                name: "Venta");

            migrationBuilder.DropTable(
                name: "Proveedor");

            migrationBuilder.DropTable(
                name: "Producto");

            migrationBuilder.DropTable(
                name: "CanalVenta");

            migrationBuilder.DropTable(
                name: "Cliente");

            migrationBuilder.DropTable(
                name: "Categoria");
        }
    }
}
