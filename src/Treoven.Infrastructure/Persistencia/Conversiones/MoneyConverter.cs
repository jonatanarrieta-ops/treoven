using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Treoven.Domain.Common;

namespace Treoven.Infrastructure.Persistencia.Conversiones;

// SQLite no tiene decimal. Lo guardaría como texto y no podría sumarlo, compararlo ni ordenarlo bien.
public sealed class MoneyConverter() : ValueConverter<Money, long>(
    monto => monto.Centavos,
    centavos => Money.DesdeCentavos(centavos));
