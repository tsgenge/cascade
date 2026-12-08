using CascadeEsdm.Contracts.ValueObjects;

namespace CascadeEsdm.TestDomain.People.ValueObjects;

public record PersonId(Guid Value) : IValueObject<Guid>;
