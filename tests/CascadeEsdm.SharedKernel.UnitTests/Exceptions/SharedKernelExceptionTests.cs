using CascadeEsdm.SharedKernel.Exceptions;
using FluentAssertions;

namespace CascadeEsdm.SharedKernel.UnitTests.Exceptions;

public class SharedKernelExceptionTests
{
    [Fact]
    public void ExceptionBase_DefaultConstructor_UsesInternalServerError()
    {
        var exception = new TestExceptionBase();

        exception.HttpStatusCode.Should().Be(418);
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void ExceptionBase_MessageConstructor_PreservesMessage()
    {
        var exception = new TestExceptionBase("message");

        exception.Message.Should().Be("message");
        exception.HttpStatusCode.Should().Be(500);
    }

    [Fact]
    public void ExceptionBase_MessageAndInnerConstructor_PreservesBoth()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new TestExceptionBase("message", inner);

        exception.Message.Should().Be("message");
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void ExceptionBase_MessageAndStatusConstructor_PreservesBoth()
    {
        var exception = new TestExceptionBase("message", 409);

        exception.Message.Should().Be("message");
        exception.HttpStatusCode.Should().Be(409);
    }

    [Fact]
    public void ExceptionBase_MessageStatusAndInnerConstructor_PreservesAllValues()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new TestExceptionBase("message", 409, inner);

        exception.Message.Should().Be("message");
        exception.HttpStatusCode.Should().Be(409);
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void ExceptionBase_PublicMessage_CanBeExposedByDerivedException()
    {
        var exception = new TestExceptionBase("hidden", "public");

        exception.PublicMessage.Should().Be("public");
        exception.Message.Should().Be("hidden");
    }

    [Fact]
    public void AggregateExceptionBase_Constructors_PreserveMessagesStatusesAndInnerExceptions()
    {
        var inner = new InvalidOperationException("inner");
        var defaultException = new TestAggregateExceptionBase();
        var messageException = new TestAggregateExceptionBase("message");
        var innerException = new TestAggregateExceptionBase("message", [inner]);
        var statusException = new TestAggregateExceptionBase("message", 409);
        var fullException = new TestAggregateExceptionBase("message", 409, [inner]);

        defaultException.HttpStatusCode.Should().Be(418);
        messageException.Message.Should().Contain("message");
        innerException.InnerExceptions.Should().ContainSingle().Which.Should().BeSameAs(inner);
        statusException.HttpStatusCode.Should().Be(409);
        fullException.HttpStatusCode.Should().Be(409);
        fullException.InnerExceptions.Should().ContainSingle().Which.Should().BeSameAs(inner);
    }

    [Fact]
    public void BusEntityMissingException_WithInnerException_PreservesEntityPathStatusAndInnerException()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new BusEntityMissingException("orders", inner);

        exception.EntityPath.Should().Be("orders");
        exception.HttpStatusCode.Should().Be(404);
        exception.Message.Should().Be("The queue or topic 'orders' was not found.");
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void BusEntityMissingException_WithoutInnerException_PreservesEntityPath()
    {
        var exception = new BusEntityMissingException("orders");

        exception.EntityPath.Should().Be("orders");
        exception.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void ConflictException_UsesConflictStatusAndMessage()
    {
        var exception = new ConflictException("already exists");

        exception.Message.Should().Be("already exists");
        exception.HttpStatusCode.Should().Be(409);
    }

    [Fact]
    public void BadMessageFormatException_PreservesEntityPathSessionAndInnerException()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new BadMessageFormatException("orders", "session-1", inner);

        exception.EntityPath.Should().Be("orders");
        exception.SessionId.Should().Be("session-1");
        exception.HttpStatusCode.Should().Be(400);
        exception.InnerException.Should().BeSameAs(inner);
    }

    private sealed class TestExceptionBase : ExceptionBase
    {
        public TestExceptionBase() : base(418) { }
        public TestExceptionBase(string message) : base(message) { }
        public TestExceptionBase(string message, Exception inner) : base(message, inner) { }
        public TestExceptionBase(string message, int httpStatus) : base(message, httpStatus) { }
        public TestExceptionBase(string message, int httpStatus, Exception inner) : base(message, httpStatus, inner) { }
        public TestExceptionBase(string message, string publicMessage) : base(message)
        {
            PublicMessage = publicMessage;
        }
    }

    private sealed class TestAggregateExceptionBase : AggregateExceptionBase
    {
        public TestAggregateExceptionBase() : base(418) { }
        public TestAggregateExceptionBase(string message) : base(message) { }
        public TestAggregateExceptionBase(string message, Exception[] inners) : base(message, inners) { }
        public TestAggregateExceptionBase(string message, int httpStatus) : base(message, httpStatus) { }
        public TestAggregateExceptionBase(string message, int httpStatus, Exception[] inners) : base(message, httpStatus, inners) { }
    }
}
