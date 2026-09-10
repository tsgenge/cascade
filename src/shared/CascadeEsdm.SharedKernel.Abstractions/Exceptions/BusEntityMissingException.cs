namespace CascadeEsdm.SharedKernel.Exceptions;

public class BusEntityMissingException : ExceptionBase
{
    public string EntityPath { get; set; }

    public BusEntityMissingException(string entityPath, Exception inner)
        : base($"The queue or topic '{entityPath}' was not found.", 404, inner)
    {
        EntityPath = entityPath;
    }

    public BusEntityMissingException(string entityPath)
        : base($"The queue or topic '{entityPath}' was not found.", 404)
    {
        EntityPath = entityPath;
    }
}
