using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Projecting.Configuration;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace CascadeEsdm.ReadModel.Composition;

public class ProjectionBuilder
{
    private readonly IServiceCollection _services;

    public ProjectionBuilder(IServiceCollection services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
    }

    internal List<Type> Views { get; } = [];

    internal List<Type> ViewsMissingProfileConfigurations { get; } = [];

    public ProjectionBuilder AddView<TView, TContainer>()
        where TView : IView
        where TContainer : IDocumentContainerDefinition
    {
        return AddView(typeof(TView), typeof(TContainer));
    }

    public ProjectionBuilder AddView(Type viewType, Type containerType)
    {
        if (!typeof(IView).IsAssignableFrom(viewType)) {
            throw new InvalidOperationException($"The provided view does not implement IView ({viewType.FullName}).");
        }

        if (!typeof(IDocumentContainerDefinition).IsAssignableFrom(containerType)) {
            throw new InvalidOperationException(
                $"The provided container does not implement IDocumentContainerDefinition ({containerType.FullName}).");
        }

        if (Views.All(v => v.FullName != viewType.FullName)) {
            RegisterViewProfileConfigurations(viewType);
            var storeInterface = typeof(IViewProjectionStore<>).MakeGenericType(viewType);
            var storeType = typeof(ViewProjectionStore<,>).MakeGenericType(viewType, containerType);
            _services.AddScoped(storeInterface, storeType);
            Views.Add(viewType);
        }

        return this;
    }

    public ProjectionBuilder AddViewsFromAssembly<TExampleType>(Func<Type, Type?> getContainerDefinitionForView)
    {
        var assembly = typeof(TExampleType).Assembly;
        var viewTypes = GetViewTypes(assembly);
        var containerLessTypes = new List<Type>();
        foreach (var viewType in viewTypes) {
            var containerType = getContainerDefinitionForView(viewType);
            if (containerType != null) {
                AddView(viewType, containerType);
            }
            else {
                containerLessTypes.Add(viewType);
            }
        }

        if (containerLessTypes.Any()) {
            throw new InvalidOperationException(
                string.Join("\n",
                    containerLessTypes.Select(t =>
                        $"Could not determine Document Container Type (IDocumentContainerDefinition) for view {t.Name}")));
        }

        return this;
    }

    internal void ThrowIfViewsMissingProfileConfigurations()
    {
        if (ViewsMissingProfileConfigurations.Count == 0)
            return;

        throw new InvalidOperationException(
            "Every view added with AddView must have at least one concrete ViewProfileConfiguration<TView> " +
            "defined in the same assembly as the view. Missing configuration for:\n" +
            string.Join("\n", ViewsMissingProfileConfigurations.Select(viewType => $"- {viewType.FullName}")));
    }

    private void RegisterViewProfileConfigurations(Type viewType)
    {
        var configurationInterface = typeof(IViewProfileConfiguration<>).MakeGenericType(viewType);
        var configurationTypes = viewType.Assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, ContainsGenericParameters: false } &&
                        configurationInterface.IsAssignableFrom(t))
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .ToArray();

        if (configurationTypes.Length == 0) {
            ViewsMissingProfileConfigurations.Add(viewType);
            return;
        }

        foreach (var configurationType in configurationTypes) {
            if (_services.All(d => d.ServiceType != configurationInterface ||
                                   d.ImplementationType != configurationType)) {
                _services.AddTransient(configurationInterface, configurationType);
            }
        }
    }

    private static Type[] GetViewTypes(Assembly assembly)
    {
        return assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(IView).IsAssignableFrom(t))
            .ToArray();
    }
}
