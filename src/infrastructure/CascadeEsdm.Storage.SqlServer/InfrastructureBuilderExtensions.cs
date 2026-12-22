using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.Storage.SqlServer;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class InfrastructureBuilderExtensions
{
    public static InfrastructureBuilder UsingSqlServerStorage(
        this InfrastructureBuilder builder,
        Action<SqlServerStorageBuilder> configure)
    {
        var storageBuilder = new SqlServerStorageBuilder(builder);
        configure(storageBuilder);
        storageBuilder.Build();
        return builder;
    }
}
