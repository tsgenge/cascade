using CascadeEsdm.WriteModel.Exceptions;
using CascadeEsdm.WriteModel.Tests.UnitTests.CommandHandling;
using FluentAssertions;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.Exceptions;

public class WriteModelExceptionTests
{
    [Fact]
    public void CommandProcessingException_PreservesInnerException()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new CommandProcessingException(inner);

        exception.Message.Should().Be("The command failed to process successfully.");
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void ConfigurationException_PreservesMessageAndOptionalInnerException()
    {
        var inner = new InvalidOperationException("inner");

        new ConfigurationException("configuration").Message.Should().Be("configuration");
        var withInner = new ConfigurationException("configuration", inner);
        withInner.Message.Should().Be("configuration");
        withInner.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void EventHydrationException_IncludesEventAndAggregateTypeNames()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new EventHydrationException(inner, typeof(string), typeof(TestAggregate));

        exception.Message.Should().Be("Event hydration failed for String in aggregate TestAggregate.");
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void EventWritingException_PreservesInnerException()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new EventWritingException(inner);

        exception.Message.Should().Be("Unable to write command events to stream.");
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void InvalidCommandExecutorImplementation_IncludesCommandNameAndGuidance()
    {
        var exception = new InvalidCommandExecutorImplementation("AddPerson");

        exception.Message.Should().Contain("AddPerson");
        exception.Message.Should().Contain("CommandEnvelope.CreateEvent");
    }

    [Fact]
    public void MissingExecutorException_PreservesMissingExecutorNames()
    {
        var missing = new[] { "AddPerson", "RemovePerson" };

        var exception = new MissingExecutorException(missing);

        exception.Message.Should().Be("Commands are missing executors.");
        exception.MissingExecutors.Should().BeSameAs(missing);
    }

    [Fact]
    public void NotFoundException_Constructors_PreserveMessagesAndInnerExceptions()
    {
        var inner = new InvalidOperationException("inner");

        new NotFoundException().HttpStatusCode.Should().Be(404);
        var withMessage = new NotFoundException("missing");
        withMessage.Message.Should().Be("missing");
        withMessage.HttpStatusCode.Should().Be(404);
        var withInner = new NotFoundException("missing", inner);
        withInner.Message.Should().Be("missing");
        withInner.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void PolicyFailures_ToString_ListsPolicyNamesAndExposesExceptions()
    {
        var first = new InvalidOperationException("first");
        var second = new ArgumentException("second");
        var failures = new PolicyFailures([
            new PolicyFailure("FirstPolicy", first),
            new PolicyFailure("SecondPolicy", second)
        ]);

        failures.ToString().Should().Be("One or more policies failed to execute: FirstPolicy, SecondPolicy");
        failures.Exceptions.Should().Equal(first, second);
    }

    [Fact]
    public void PolicyExecutionException_UsesFailureMessageAndInnerExceptions()
    {
        var failure = new PolicyFailure("FirstPolicy", new InvalidOperationException("first"));
        var failures = new PolicyFailures([failure]);

        var exception = new PolicyExecutionException(failures);

        exception.Message.Should().Contain(failures.ToString());
        exception.InnerExceptions.Should().ContainSingle().Which.Should().BeSameAs(failure.Exception);
    }

    [Fact]
    public void UnauthorizedException_DefaultConstructor_UsesForbiddenStatus()
    {
        var exception = new UnauthorizedException();

        exception.Message.Should().Be("The command or query was unauthorised.");
        exception.HttpStatusCode.Should().Be(403);
    }

    [Fact]
    public void UnauthorizedException_MessageConstructor_PreservesMessageAndForbiddenStatus()
    {
        var exception = new UnauthorizedException("denied");

        exception.Message.Should().Be("denied");
        exception.HttpStatusCode.Should().Be(403);
    }

    [Fact]
    public void UnauthorizedException_StatusConstructor_PreservesCustomStatus()
    {
        var exception = new UnauthorizedException(401);

        exception.HttpStatusCode.Should().Be(401);
    }

    [Fact]
    public void UnauthorizedException_MessageAndInnerConstructor_PreservesBothAndForbiddenStatus()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new UnauthorizedException("denied", inner);

        exception.Message.Should().Be("denied");
        exception.InnerException.Should().BeSameAs(inner);
        exception.HttpStatusCode.Should().Be(403);
    }

    [Fact]
    public void UnauthorizedException_MessageAndStatusConstructor_PreservesBoth()
    {
        var exception = new UnauthorizedException("denied", 401);

        exception.Message.Should().Be("denied");
        exception.HttpStatusCode.Should().Be(401);
    }

    [Fact]
    public void UnauthorizedException_MessageStatusAndInnerConstructor_PreservesAllValues()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new UnauthorizedException("denied", 401, inner);

        exception.Message.Should().Be("denied");
        exception.HttpStatusCode.Should().Be(401);
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void UnknownCommandException_PreservesCommandAndAggregateSource()
    {
        var exception = new UnknownCommandException("AddPerson", "Person");

        exception.Command.Should().Be("AddPerson");
        exception.AggregateSource.Should().Be("Person");
        exception.HttpStatusCode.Should().Be(400);
    }

    [Fact]
    public void UnknownEventException_PreservesEventAndAggregateSource()
    {
        var exception = new UnknownEventException("PersonAdded", "Person");

        exception.Event.Should().Be("PersonAdded");
        exception.AggregateSource.Should().Be("Person");
        exception.HttpStatusCode.Should().Be(400);
    }
}
