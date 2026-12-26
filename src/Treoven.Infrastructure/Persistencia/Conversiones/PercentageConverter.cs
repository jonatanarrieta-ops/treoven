using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Treoven.Domain.Common;

namespace Treoven.Infrastructure.Persistencia.Conversiones;

public sealed class PercentageConverter() : ValueConverter<Percentage, int>(
    porcentaje => porcentaje.PuntosBasicos,
    puntosBasicos => Percentage.DesdePuntosBasicos(puntosBasicos));
