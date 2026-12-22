using CascadeEsdm.Contracts.Security;
using CascadeEsdm.ReadModel.ValueObjects;

namespace CascadeEsdm.ReadModel.Querying;

public interface IModelScopeResolver<TModel>
{
    ViewScope Resolve(AuthenticatedContext securityContext, Guid? parentId);
}

public interface IModelNotificationGroupResolver<TModel>
{
    NotificationGroup Resolve(ViewScope scope);
}
