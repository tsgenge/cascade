using AutoMapper;
using CascadeEsdm.ReadModel.Infrastructure;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Projecting.Configuration;
using CascadeEsdm.ReadModel.Projecting.Decorators;
using CascadeEsdm.SharedKernel.Composition;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace CascadeEsdm.ReadModel.Composition;

public static class ReadModelBuilderExtensions
{
    public static ReadModelBuilder UsingProjection(this ReadModelBuilder builder, Action<ProjectionBuilder> projectionConfiguration)
    {
        builder.Services.AddGeneric(typeof(IViewEventMapper<>), typeof(ViewEventMapper<>));
        builder.Services.AddGeneric(typeof(IViewEventRegister<>), typeof(ViewEventRegister<>), ServiceLifetime.Singleton);
        builder.Services.AddGeneric(typeof(IEventCapabilityEvaluator<>), typeof(EventCapabilityEvaluator<>));
        builder.Services.AddGeneric(typeof(IViewCapabilityEvaluator<>), typeof(ViewCapabilityEvaluator<>));
        builder.Services.AddGeneric(typeof(IViewSequenceStore<>), typeof(SequenceStore<>));
        builder.Services.AddGeneric(typeof(IProjectionScopeResolver<>), typeof(ProjectionScopeResolver<>));
        builder.Services.AddGeneric(typeof(IViewProjectionStore<>), typeof(ViewProjectionStore<>));

        var projectionBuilder = new ProjectionBuilder(builder.Services);
        projectionConfiguration(projectionBuilder);
        projectionBuilder.ValidateAndRegisterViews();

        var viewTypes = projectionBuilder.Views;
        foreach (var viewType in viewTypes) {
            var projectorInterface = typeof(IViewProjector<>).MakeGenericType(viewType);
            var projectorImplementation = typeof(ViewProjector<>).MakeGenericType(viewType);
            builder.Services.AddScoped(projectorInterface, projectorImplementation);
        }

        builder.Services.AddGenericDecorator(typeof(IViewProjector<>), typeof(ProjectorNotificationDecorator<>));
        builder.Services.AddGenericDecorator(typeof(IViewProjector<>), typeof(ProjectorReplayDecorator<>));
        builder.Services.AddGenericDecorator(typeof(IViewProjector<>), typeof(ProjectorConcurrencyDecorator<>));
        builder.Services.AddGenericDecorator(typeof(IViewProjector<>), typeof(ProjectorTelemetryDecorator<>));

        builder.Services.RegisterAutomapper(viewTypes.ToArray());

        //TODO: Talk about Automapper converters, including those used to locate partitions.

        if (builder.Services.All(s => s.ServiceType != typeof(IViewNotificationService))) {
            throw new InvalidOperationException(
                "The ViewNotificationService must be defined in the WithInfrastructure() call.");
        }

        return builder;
    }

    private static void RegisterAutomapper(this IServiceCollection services, params Type[] viewTypes)
    {
        services.AddSingleton(sp => new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<GlobalViewProfile>();

            var genericProfileType = typeof(RootViewProfile<>);
            foreach (var viewType in viewTypes) {
                var viewProfileType = genericProfileType.MakeGenericType(viewType);
                var profile = ActivatorUtilities.CreateInstance(sp, viewProfileType);
                cfg.AddProfile((Profile)profile);
            }
        }, sp.GetService<ILoggerFactory>() ?? NullLoggerFactory.Instance));

        services.AddScoped(sp =>
        {
            var context = sp.GetRequiredService<MapperConfiguration>();
            return context.CreateMapper(sp.GetService);
        });
    }
}
