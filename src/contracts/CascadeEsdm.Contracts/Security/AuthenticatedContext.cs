using CascadeEsdm.Contracts.ValueObjects;

namespace CascadeEsdm.Contracts.Security;

public record AuthenticatedContext
{
    public AuthenticatedContext(UserIdentity user, Tenant tenant)
    {
        User = user;
        Tenant = tenant;
    }

    public UserIdentity User { get; }
    public Tenant Tenant { get; }
    public static AuthenticatedContext Empty => new(new UserIdentity(Guid.Empty), new Tenant(Guid.Empty));
}