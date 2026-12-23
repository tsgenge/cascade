using CascadeEsdm.Contracts.Security;

namespace CascadeEsdm.ReadModel.Querying;

public interface IQueryContext
{
    AuthenticatedContext SecurityContext { get; }
    Guid? ParentId { get; }
}
