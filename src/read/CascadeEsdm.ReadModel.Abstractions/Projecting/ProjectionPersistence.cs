using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.ReadModel.Views;

namespace CascadeEsdm.ReadModel.Projecting;

public enum ProjectionRowOperation
{
    Equal,
    StringContains,
    ArrayContains
}

public abstract record ProjectionRowSelection;

public sealed record ProjectionSourceSelection : ProjectionRowSelection
{
    public ProjectionSourceSelection(string subject)
    {
        Subject = subject ?? throw new ArgumentNullException(nameof(subject));
    }

    public string Subject { get; }
}

public sealed record ProjectionPropertySelection : ProjectionRowSelection
{
    public ProjectionPropertySelection(string propertyPath, Guid value, ProjectionRowOperation operation)
    {
        if (string.IsNullOrWhiteSpace(propertyPath))
            throw new ArgumentException("A row locator property path is required.", nameof(propertyPath));

        PropertyPath = propertyPath;
        Value = value;
        Operation = operation;
    }

    public string PropertyPath { get; }
    public Guid Value { get; }
    public ProjectionRowOperation Operation { get; }
}

public sealed record ProjectionRowQuery
{
    public ProjectionRowQuery(Type viewType, string viewName, ViewScope scope, ProjectionRowSelection selection)
    {
        ViewType = viewType ?? throw new ArgumentNullException(nameof(viewType));
        ViewName = string.IsNullOrWhiteSpace(viewName) ? throw new ArgumentException("A view name is required.", nameof(viewName)) : viewName;
        Scope = scope ?? throw new ArgumentNullException(nameof(scope));
        Selection = selection ?? throw new ArgumentNullException(nameof(selection));
    }

    public Type ViewType { get; }
    public string ViewName { get; }
    public ViewScope Scope { get; }
    public ProjectionRowSelection Selection { get; }
}

public sealed record ProjectionWriteContext
{
    public ProjectionWriteContext(Type viewType, string viewName, ViewScope scope, string subject)
    {
        ViewType = viewType ?? throw new ArgumentNullException(nameof(viewType));
        ViewName = string.IsNullOrWhiteSpace(viewName) ? throw new ArgumentException("A view name is required.", nameof(viewName)) : viewName;
        Scope = scope ?? throw new ArgumentNullException(nameof(scope));
        Subject = subject ?? throw new ArgumentNullException(nameof(subject));
    }

    public Type ViewType { get; }
    public string ViewName { get; }
    public ViewScope Scope { get; }
    public string Subject { get; }
}

public interface IViewProjectionPersistence<TView>
    where TView : IView
{
    Task<IReadOnlyList<TView>> GetRowsAsync(ProjectionRowQuery query, CancellationToken token = default);
    Task<IReadOnlyList<TView>> DeleteRowsAsync(ProjectionRowQuery query, CancellationToken token = default);
    Task SaveRowsAsync(IReadOnlyList<TView> rows, ProjectionWriteContext context, CancellationToken token = default);
}
