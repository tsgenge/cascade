namespace CascadeEsdm.SharedKernel.Infrastructure.Messaging;

public record MessageOptions
{
    public MessageOptions(SessionId? sessionId = null)
    {
        SessionId = sessionId;
    }

    public SessionId? SessionId { get; }

    public static MessageOptions Empty { get; } = new();
}
