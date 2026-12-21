using CascadeEsdm.Contracts.ValueObjects;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CascadeEsdm.Contracts.Serialisation;

public class ValueObjectConverter : JsonConverter<IValueObject>
{
    public override bool CanConvert(Type typeToConvert)
    {
        // The converter applies to all types that implement IValueObject<TValue>
        return typeof(IValueObject).IsAssignableFrom(typeToConvert);
    }

    public override IValueObject Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // Use reflection to determine the generic type argument (TValue)
        var valueObjectType = typeToConvert;
        var valueType = valueObjectType.GetInterface("IValueObject`1")?.GenericTypeArguments[0]
            ?? throw new JsonException($"Unable to determine value type for {typeToConvert.FullName}.");

        // Deserialize the value
        var value = JsonSerializer.Deserialize(ref reader, valueType, options);

        // Find the constructor that takes a TValue argument
        var constructor = valueObjectType.GetConstructor(new[] { valueType });
        if (constructor == null) {
            throw new JsonException($"No suitable constructor found for {typeToConvert.FullName}.");
        }

        // Create the value object using the deserialized value
        return (IValueObject)constructor.Invoke(new[] { value });
    }

    public override void Write(Utf8JsonWriter writer, IValueObject valueObject, JsonSerializerOptions options)
    {
        // Get the value type (TValue)
        var valueObjectType = valueObject.GetType();
        var valueType = valueObjectType.GetInterface("IValueObject`1")?.GenericTypeArguments[0]
            ?? throw new JsonException($"Unable to determine value type for {valueObjectType.FullName}.");

        // Serialize the value
        var valueProperty = valueObjectType.GetProperty("Value")
            ?? throw new JsonException($"No public Value property found for {valueObjectType.FullName}.");
        var value = valueProperty.GetValue(valueObject);
        JsonSerializer.Serialize(writer, value, valueType, options);
    }
}