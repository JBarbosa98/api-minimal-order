using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Infrastructure.Persistence.Converters;

public sealed class ResponsibleConverter() : ValueConverter<Responsible, string>(
    responsible => responsible.Value,
    value => Responsible.FromStored(value));
