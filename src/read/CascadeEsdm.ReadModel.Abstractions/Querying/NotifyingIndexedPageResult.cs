using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.SharedKernel.Querying;

namespace CascadeEsdm.ReadModel.Querying;

public record NotifyingIndexedPageResult<TItem> : IndexedPageResult<TItem>, INotifyingResult
{
    public NotifyingIndexedPageResult(IReadOnlyList<TItem> page, int totalCount, int pageIndex, int pageSize,
        NotificationGroup notificationGroup)
        : base(page, totalCount, pageIndex, pageSize)
    {
        NotificationGroup = notificationGroup ?? throw new ArgumentNullException(nameof(notificationGroup));
    }

    public NotificationGroup NotificationGroup { get; }
}
