using CascadeEsdm.ReadModel.ValueObjects;

namespace CascadeEsdm.ReadModel.Querying;

public record NotifyingSingleResult<TView> : INotifyingResult, ISingleResult<TView>
{
    public NotifyingSingleResult(TView? result, NotificationGroup notificationGroup)
    {
        Result = result;
        NotificationGroup = notificationGroup ?? throw new ArgumentNullException(nameof(notificationGroup));
    }

    public NotificationGroup NotificationGroup { get; }
    public TView? Result { get; }
}
