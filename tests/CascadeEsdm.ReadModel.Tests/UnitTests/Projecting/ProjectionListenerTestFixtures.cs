using CascadeEsdm.Contracts.Events;
using CascadeEsdm.ReadModel.Views;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Projecting;

public record ProjectionTestEvent(Guid Id) : IDomainEvent;

public class ProjectionViewA : IView
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public DateTimeOffset Created { get; set; }
    public DateTimeOffset Modified { get; set; }
    public IList<string> ClientPermissions { get; set; } = new List<string>();
}

public class ProjectionViewB : IView
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public DateTimeOffset Created { get; set; }
    public DateTimeOffset Modified { get; set; }
    public IList<string> ClientPermissions { get; set; } = new List<string>();
}
