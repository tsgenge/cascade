namespace CascadeEsdm.ReadModel.Projecting;

internal sealed class ProjectionFailedException : Exception
{
    public ProjectionFailedException(string message) : base(message)
    {
    }

    public ProjectionFailedException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
