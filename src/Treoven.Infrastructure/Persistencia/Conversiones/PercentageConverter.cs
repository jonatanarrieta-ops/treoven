using Treoven.Domain.Common;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Treoven.Infrastructure.Persistencia.Conversiones;

public sealed class PercentageConverter() : ValueConverter<Percentage, int>(
    porcentaje => porcentaje.PuntosBasicos,
    puntosBasicos => Percentage.DesdePuntosBasicos(puntosBasicos));
