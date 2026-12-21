using Ledger.Domain.Common;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Ledger.Infrastructure.Persistencia.Conversiones;

public sealed class PercentageConverter() : ValueConverter<Percentage, int>(
    porcentaje => porcentaje.PuntosBasicos,
    puntosBasicos => Percentage.DesdePuntosBasicos(puntosBasicos));
