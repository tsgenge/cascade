using CascadeEsdm.ReadModel.Views;

namespace CascadeEsdm.ReadModel.ValueObjects;

/// <summary>
///     The result of applying an event to a single view row: the row, the logical scope it lives in,
///     and the effect the event had on it.
/// </summary>
public record Projection<TView>
    where TView : IView
{
    public Projection(ProjectionEffect effect, TView view, ViewScope scope)
    {
        Effect = effect;
        View = view ?? throw new ArgumentNullException(nameof(view));
        Scope = scope ?? throw new ArgumentNullException(nameof(scope));
        NotificationGroup = scope.AsNotificationGroup();
    }

    public ProjectionEffect Effect { get; }
    public TView View { get; }
    public ViewScope Scope { get; }
    public NotificationGroup NotificationGroup { get; }
}

/// <summary>
///     The effect an event had on a view row.
/// </summary>
public enum ProjectionEffect
{
    Added,
    Changed,
    Removed
}
