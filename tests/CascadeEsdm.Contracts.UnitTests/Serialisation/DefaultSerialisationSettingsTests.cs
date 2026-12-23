using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Serialisation;
using CascadeEsdm.TestDomain.People.Events;
using FluentAssertions;
using System.Text.Json;

namespace CascadeEsdm.Contracts.UnitTests.Serialisation;

public class DefaultSerialisationSettingsTests
{
    [Fact]
    public void ReplacingWithCustomAssemblyName_RewritesEventAssemblyNameInTypeDiscriminator()
    {
        var options = DefaultSerialisationSettings.ReplacingWithCustomAssemblyName("Example.Schema");
        IDomainEvent domainEvent = new PersonAdded(Guid.NewGuid(), "Ada", "Lovelace", "123");

        var json = JsonSerializer.Serialize(domainEvent, options);

        json.Should().Contain("CascadeEsdm.TestDomain.People.Events.PersonAdded, Example.Schema");
        json.Should().NotContain("CascadeEsdm.TestDomain.People.Events.PersonAdded, CascadeEsdm.TestDomain");
    }

    [Fact]
    public void ReplacingWithCustomAssemblyName_IncludesPolymorphicValueObjectAndEnumConverters()
    {
        var options = DefaultSerialisationSettings.ReplacingWithCustomAssemblyName("Example.Schema");

        options.PropertyNamingPolicy.Should().Be(JsonNamingPolicy.CamelCase);
        options.IncludeFields.Should().BeTrue();
        options.WriteIndented.Should().BeTrue();
        options.Converters.Should().HaveCount(3);
    }
}
