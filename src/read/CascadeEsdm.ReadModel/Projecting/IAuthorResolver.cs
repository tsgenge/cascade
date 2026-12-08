using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;

namespace CascadeEsdm.ReadModel.Projecting;

/// <summary>
///     Resolves the <see cref="UserIdentity" /> of the user who authored a view row,
///     used when projecting into an <see cref="Views.IAuthoredView" />.
/// </summary>
internal interface IAuthorResolver
{
    Task<UserIdentity?> ResolveAsync(AuthenticatedContext context);
}
