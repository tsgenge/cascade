using CascadeEsdm.SharedKernel.Composition;

namespace CascadeEsdm.ReadModel.Composition;

public static class ProjectionListenerReadModelBuilderExtensions
{
    public static ReadModelBuilder AddProjectionListener(this ReadModelBuilder builder,
        Action<ProjectionListenerBuilder>? configure = null)
    {
        return builder.AddProjectionListener(name: null, configure);
    }

    public static ReadModelBuilder AddProjectionListener(this ReadModelBuilder builder,
        string? name, Action<ProjectionListenerBuilder>? configure = null)
    {
        if (builder == null)
            throw new ArgumentNullException(nameof(builder));

        var listenerBuilder = new ProjectionListenerBuilder(builder.Services, name);
        configure?.Invoke(listenerBuilder);
        listenerBuilder.Build();

        return builder;
    }
}
