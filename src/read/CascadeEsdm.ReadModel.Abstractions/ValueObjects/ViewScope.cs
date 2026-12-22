using CascadeEsdm.ReadModel.Utilities;

namespace CascadeEsdm.ReadModel.ValueObjects;

public record ViewScope
{
    public ViewScope(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("A view scope value is required.", nameof(value));

        Value = value;
    }

    public string Value { get; }

    public NotificationGroup AsNotificationGroup() => new(Value.ToGuid());
}
