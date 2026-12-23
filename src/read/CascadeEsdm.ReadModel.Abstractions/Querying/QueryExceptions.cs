namespace CascadeEsdm.ReadModel.Querying;

public class QueryConfigurationException : InvalidOperationException
{
    public QueryConfigurationException(string message)
        : base(message) { }

    public QueryConfigurationException(string message, Exception innerException)
        : base(message, innerException) { }
}

public class QueryCapabilityException : InvalidOperationException
{
    public QueryCapabilityException(string message)
        : base(message) { }
}

public class QueryValidationException : ArgumentException
{
    public QueryValidationException(string message)
        : base(message) { }

    public QueryValidationException(string message, Exception innerException)
        : base(message, innerException) { }
}
