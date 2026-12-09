using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Serialisation;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using CascadeEsdm.TestDomain.People.Events;
using CascadeEsdm.WriteModel.EventStream;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using System.Text.Json;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.EventStream;

public class EventStreamPublisherTests
{
    private readonly FakeEventStreamFeed _feed = new();
    private readonly IMessageSender _sender = Substitute.For<IMessageSender>();
    private readonly CapturingLogger _logger = new();
    private readonly JsonSerializerOptions _serializerOptions = DefaultSerialisationSettings.ForMessageBus();

    private readonly List<(string Topic, List<Message> Messages, Func<Message, MessageOptions?> Resolver)>
        _sentBatches = new();

    private EventStreamPublisher CreateSut(string topic = "test-topic",
        Func<EventEnvelope, string?>? sessionIdProvider = null,
        Func<EventEnvelope, string>? topicResolver = null)
    {
        _sentBatches.Clear();
        _sender.SendBatchAsync(Arg.Any<string>(), Arg.Any<IEnumerable<Message>>(),
                Arg.Any<Func<Message, MessageOptions?>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                _sentBatches.Add((
                    (string)call[0],
                    ((IEnumerable<Message>)call[1]).ToList(),
                    (Func<Message, MessageOptions?>)call[2]));
                return Task.CompletedTask;
            });
        return new EventStreamPublisher(_feed, _sender, _serializerOptions,
            topicResolver ?? (_ => topic), sessionIdProvider ?? (envelope => envelope.Subject.Value), _logger);
    }

    private async Task StartAndCaptureHandlerAsync(EventStreamPublisher? sut = null)
    {
        sut ??= CreateSut();
        await sut.StartAsync(CancellationToken.None);
        _feed.Handler.Should().NotBeNull();
    }

    private static EventDocument CreateDocument(EventEnvelope? envelope = null)
    {
        envelope ??= TestTools.CreateEventEnvelope(new PersonAdded(Guid.NewGuid(), "John", "Doe", "0400000000"));
        return new EventDocument(envelope.Id, "test-partition", envelope);
    }

    [Fact]
    public async Task StartAsync_StartsFeed()
    {
        var sut = CreateSut();
        await sut.StartAsync(CancellationToken.None);

        _feed.StartCount.Should().Be(1);
    }

    [Fact]
    public async Task StartAsync_LogsFeedStartedEvent()
    {
        var sut = CreateSut();
        await sut.StartAsync(CancellationToken.None);

        _logger.Entries.Should().Contain(e => e.LogLevel == LogLevel.Information && e.EventId.Id == 7000);
    }

    [Fact]
    public async Task StopAsync_StopsFeed()
    {
        var sut = CreateSut();
        await sut.StopAsync(CancellationToken.None);

        _feed.StopCount.Should().Be(1);
    }

    [Fact]
    public async Task HandleBatch_SendsMessagesInReceivedOrder()
    {
        var sut = CreateSut();
        await StartAndCaptureHandlerAsync(sut);
        var envelopes = Enumerable.Range(0, 3)
            .Select(_ => TestTools.CreateEventEnvelope(new PersonAdded(Guid.NewGuid(), "A", "B", "1")))
            .ToList();
        var documents = envelopes.Select(e => CreateDocument(e)).ToList();

        await _feed.Handler!(documents, CancellationToken.None);

        var batch = _sentBatches.Should().ContainSingle().Subject;
        batch.Topic.Should().Be("test-topic");
        var expectedBodies = envelopes
            .Select(e => JsonSerializer.Serialize(e, _serializerOptions)).ToList();
        batch.Messages.Select(m => m.Body).Should().Equal(expectedBodies);
    }

    [Fact]
    public async Task HandleBatch_UsesSubjectValueAsDefaultSessionId()
    {
        var sut = CreateSut();
        await StartAndCaptureHandlerAsync(sut);
        var envelope = TestTools.CreateEventEnvelope(new PersonAdded(Guid.NewGuid(), "A", "B", "1"));

        await _feed.Handler!(new[] { CreateDocument(envelope) }, CancellationToken.None);

        var batch = _sentBatches.Should().ContainSingle().Subject;
        var options = batch.Resolver(batch.Messages.Single());
        options.Should().NotBeNull();
        options!.SessionId!.Value.Should().Be(envelope.Subject.Value);
    }

    [Fact]
    public async Task HandleBatch_GroupsMessagesByResolvedTopic()
    {
        var first = TestTools.CreateEventEnvelope(new PersonAdded(Guid.NewGuid(), "A", "B", "1"));
        var second = TestTools.CreateEventEnvelope(new PersonAdded(Guid.NewGuid(), "A", "B", "1"));
        var topicBySubject = new Dictionary<Guid, string>
        {
            [first.Subject.Id] = "topic-a",
            [second.Subject.Id] = "topic-b"
        };
        var sut = CreateSut(sessionIdProvider: _ => null,
            topicResolver: envelope => topicBySubject[envelope.Subject.Id]);
        await sut.StartAsync(CancellationToken.None);

        await _feed.Handler!(new[] { CreateDocument(first), CreateDocument(second) }, CancellationToken.None);

        _sentBatches.Select(b => b.Topic).Should().BeEquivalentTo("topic-a", "topic-b");
        _sentBatches.Should().OnlyContain(b => b.Messages.Count == 1);
    }

    [Fact]
    public async Task HandleBatch_WhenSessionProviderReturnsNull_SendsWithoutSession()
    {
        var sut = CreateSut(sessionIdProvider: _ => null);
        await StartAndCaptureHandlerAsync(sut);

        await _feed.Handler!(new[] { CreateDocument() }, CancellationToken.None);

        var batch = _sentBatches.Should().ContainSingle().Subject;
        batch.Resolver(batch.Messages.Single()).Should().BeNull();
    }

    [Fact]
    public async Task HandleBatch_WhenSenderThrows_PropagatesExceptionForRedelivery()
    {
        var sut = CreateSut();
        await StartAndCaptureHandlerAsync(sut);
        _sender.SendBatchAsync(Arg.Any<string>(), Arg.Any<IEnumerable<Message>>(),
                Arg.Any<Func<Message, MessageOptions?>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("transient send failure"));

        var act = () => _feed.Handler!(new[] { CreateDocument() }, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("transient send failure");
    }

    [Fact]
    public async Task HandleBatch_WhenBatchEmpty_DoesNotSend()
    {
        var sut = CreateSut();
        await StartAndCaptureHandlerAsync(sut);

        await _feed.Handler!(Array.Empty<EventDocument>(), CancellationToken.None);

        _sentBatches.Should().BeEmpty();
    }

    private sealed class FakeEventStreamFeed : IEventStreamFeed<EventDocument>
    {
        public Func<IReadOnlyList<EventDocument>, CancellationToken, Task>? Handler { get; private set; }
        public int StartCount { get; private set; }
        public int StopCount { get; private set; }

        public Task StartAsync(Func<IReadOnlyList<EventDocument>, CancellationToken, Task> handler,
            CancellationToken cancellationToken)
        {
            Handler = handler;
            StartCount++;
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            StopCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingLogger : ILogger<EventStreamPublisher>
    {
        public List<(LogLevel LogLevel, EventId EventId)> Entries { get; } = new();

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, eventId));
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;
    }
}
