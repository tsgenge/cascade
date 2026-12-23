using CascadeEsdm.ReadModel.Utilities;
using FluentAssertions;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Utilities;

public class ReadModelStringExtensionsTests
{
    [Fact]
    public void ToGuid_WhenValueIsWhitespace_ReturnsEmptyGuid()
    {
        " ".ToGuid().Should().Be(Guid.Empty);
    }

    [Fact]
    public void ToGuid_WhenValueIsStable_ReturnsSameGuid()
    {
        var first = "orders/partition".ToGuid();
        var second = "orders/partition".ToGuid();

        first.Should().NotBe(Guid.Empty);
        first.Should().Be(second);
    }

    [Fact]
    public void ToGuid_WhenValuesDiffer_ReturnsDifferentGuids()
    {
        "orders/one".ToGuid().Should().NotBe("orders/two".ToGuid());
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    public void ToCamelCase_WhenValueIsNullOrEmpty_ReturnsOriginalValue(string? value, string? expected)
    {
        value!.ToCamelCase().Should().Be(expected);
    }

    [Fact]
    public void ToCamelCase_UsesDefaultDelimitersAndLowercasesSegmentStarts()
    {
        "Person/FirstName".ToCamelCase().Should().Be("person/firstName");
        "Person.FirstName".ToCamelCase().Should().Be("person.firstName");
        @"Person\FirstName".ToCamelCase().Should().Be(@"person\firstName");
    }

    [Fact]
    public void ToCamelCase_RemovesWhitespaceHyphensAndUnderscores()
    {
        "person first-name_value".ToCamelCase().Should().Be("personfirstnamevalue");
    }

    [Fact]
    public void ToCamelCase_WhenCollapsedValueIsEmpty_ReturnsEmptyString()
    {
        " -_ ".ToCamelCase().Should().BeEmpty();
    }

    [Fact]
    public void ToCamelCase_UsesCustomDelimitersInsteadOfDefaults()
    {
        "Person|FirstName".ToCamelCase(["|"]).Should().Be("person|firstName");
    }
}
