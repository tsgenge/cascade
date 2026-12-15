namespace CascadeEsdm.ReadModel.Projecting;

internal sealed class ProjectionListenerException : Exception
{
    public ProjectionListenerException(string message) : base(message)
    {
    }

    public ProjectionListenerException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
