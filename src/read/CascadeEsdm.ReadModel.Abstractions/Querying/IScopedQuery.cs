using CascadeEsdm.Contracts.Security;

namespace CascadeEsdm.ReadModel.Querying;

public interface IScopedQuery
{
    AuthenticatedContext SecurityContext { get; }
}