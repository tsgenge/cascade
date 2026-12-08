using CascadeEsdm.Contracts.ValueObjects;

namespace CascadeEsdm.SharedKernel.Infrastructure.Messaging;

public record SessionId : IValueObject<string>
{
    public SessionId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Session ID cannot be null or whitespace.", nameof(value));

        Value = value;
    }

    public string Value { get; }
}
