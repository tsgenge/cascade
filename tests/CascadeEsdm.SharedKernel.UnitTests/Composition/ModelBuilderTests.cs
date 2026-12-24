using CascadeEsdm.SharedKernel.Composition;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.SharedKernel.UnitTests.Composition;

public class ModelBuilderTests
{
    [Fact]
    public void WithReadModel_ConfiguresReadModelBuilderAgainstTheSameServiceCollection()
    {
        var services = new ServiceCollection();
        var infrastructureBuilder = new InfrastructureBuilder(services);
        var modelBuilder = new ModelBuilder(services, infrastructureBuilder);
        ReadModelBuilder? capturedBuilder = null;

        var result = modelBuilder.WithReadModel(builder => capturedBuilder = builder);

        result.Should().BeSameAs(services);
        capturedBuilder.Should().NotBeNull();
        capturedBuilder!.Services.Should().BeSameAs(services);
    }
}
