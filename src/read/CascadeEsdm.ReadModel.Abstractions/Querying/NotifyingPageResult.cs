using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.SharedKernel.Querying;

namespace CascadeEsdm.ReadModel.Querying;

public record NotifyingPageResult<TItem> : PageResult<TItem>, INotifyingResult
{
    public NotifyingPageResult(IReadOnlyList<TItem> page, PageContinuationToken continuationToken,
        NotificationGroup notificationGroup)
        : base(page, continuationToken)
    {
        NotificationGroup = notificationGroup ?? throw new ArgumentNullException(nameof(notificationGroup));
    }

    public NotificationGroup NotificationGroup { get; }
}
