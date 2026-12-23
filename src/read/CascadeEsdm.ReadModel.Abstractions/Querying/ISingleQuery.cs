namespace CascadeEsdm.ReadModel.Querying;

public interface ISingleQuery : IQueryContext
{
    Guid Id { get; }
}
