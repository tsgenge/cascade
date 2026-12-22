namespace CascadeEsdm.ReadModel.Querying;

public record SingleResult<TResult> : ISingleResult<TResult>
{
    public SingleResult(TResult? result)
    {
        Result = result;
    }

    public TResult? Result { get; }
}
