using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Projecting.Configuration;
using CascadeEsdm.ReadModel.Views;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace CascadeEsdm.ReadModel.Composition;

public class ProjectionBuilder
{
    private readonly IServiceCollection _services;
    private readonly Dictionary<Type, Type> _profileConfigurationTypes = new();
    private readonly List<ProfileConfigurationViolation> _profileConfigurationViolations = [];

    public ProjectionBuilder(IServiceCollection services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
    }

    internal List<Type> Views { get; } = [];

    public ProjectionBuilder AddView<TView>()
        where TView : IView
    {
        return AddView(typeof(TView));
    }

    public ProjectionBuilder AddView(Type viewType)
    {
        if (!typeof(IView).IsAssignableFrom(viewType)) {
            throw new InvalidOperationException($"The provided view does not implement IView ({viewType.FullName}).");
        }

        if (Views.All(v => v.FullName != viewType.FullName)) {
            DiscoverViewProfileConfiguration(viewType);
            Views.Add(viewType);
        }

        return this;
    }

    public ProjectionBuilder AddViewsFromAssembly<TExampleType>()
    {
        var viewTypes = GetViewTypes(typeof(TExampleType).Assembly);
        foreach (var viewType in viewTypes) {
            AddView(viewType);
        }

        return this;
    }

    internal void ValidateAndRegisterViews()
    {
        ThrowIfProfileConfigurationViolations();
        ThrowIfProjectionPersistenceIsMissing();

        foreach (var viewType in Views) {
            RegisterViewProfileConfiguration(viewType);
        }
    }

    private void ThrowIfProfileConfigurationViolations()
    {
        if (_profileConfigurationViolations.Count == 0)
            return;

        var innerExceptions = _profileConfigurationViolations
            .OrderBy(v => v.ViewType.FullName, StringComparer.Ordinal)
            .Select(v => new InvalidOperationException(v.ConfigurationTypes.Length == 0
                ? $"View {v.ViewType.FullName} must have exactly one concrete ViewProfileConfiguration<TView> " +
                  "defined in the same assembly as the view; none were found."
                : $"View {v.ViewType.FullName} must have exactly one concrete ViewProfileConfiguration<TView> " +
                  "defined in the same assembly as the view; multiple configurations were found: " +
                  string.Join(", ", v.ConfigurationTypes.Select(t => t.FullName))))
            .Cast<Exception>()
            .ToArray();

        throw new AggregateException(
            "Every view added with AddView must have exactly one concrete ViewProfileConfiguration<TView> " +
            "defined in the same assembly as the view.",
            innerExceptions);
    }

    private void ThrowIfProjectionPersistenceIsMissing()
    {
        var openRegistration = _services.Any(d => d.ServiceType == typeof(IViewProjectionPersistence<>));
        var missing = Views
            .Where(viewType => !openRegistration &&
                               _services.All(d => d.ServiceType != typeof(IViewProjectionPersistence<>).MakeGenericType(viewType)))
            .ToArray();

        if (missing.Length > 0) {
            throw new InvalidOperationException(
                "No view projection persistence is registered for " +
                string.Join(", ", missing.Select(v => v.FullName)) +
                ". Configure a storage provider in infrastructure before projection composition.");
        }
    }

    private void DiscoverViewProfileConfiguration(Type viewType)
    {
        var configurationBaseType = typeof(ViewProfileConfiguration<>).MakeGenericType(viewType);
        var configurationTypes = viewType.Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false } &&
                        configurationBaseType.IsAssignableFrom(t))
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .ToArray();

        if (configurationTypes.Length == 1) {
            _profileConfigurationTypes[viewType] = configurationTypes[0];
            return;
        }

        _profileConfigurationViolations.Add(new ProfileConfigurationViolation(viewType, configurationTypes));
    }

    private void RegisterViewProfileConfiguration(Type viewType)
    {
        var configurationInterface = typeof(IViewProfileConfiguration<>).MakeGenericType(viewType);
        var configurationType = _profileConfigurationTypes[viewType];
        if (_services.All(d => d.ServiceType != configurationInterface ||
                               d.ImplementationType != configurationType)) {
            _services.AddTransient(configurationInterface, configurationType);
        }
    }

    private static Type[] GetViewTypes(Assembly assembly)
    {
        return assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(IView).IsAssignableFrom(t))
            .ToArray();
    }

    private sealed record ProfileConfigurationViolation(Type ViewType, Type[] ConfigurationTypes);
}
