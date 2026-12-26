using Ivranoq.Domain.Common;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Ivranoq.Infrastructure.Persistencia.Conversiones;

public sealed class PercentageConverter() : ValueConverter<Percentage, int>(
    porcentaje => porcentaje.PuntosBasicos,
    puntosBasicos => Percentage.DesdePuntosBasicos(puntosBasicos));
