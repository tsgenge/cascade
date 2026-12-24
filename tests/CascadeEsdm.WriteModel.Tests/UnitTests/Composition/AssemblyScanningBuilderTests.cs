using CascadeEsdm.Contracts.Commands;
using CascadeEsdm.TestDomain.People;
using CascadeEsdm.TestDomain.People.Commands;
using CascadeEsdm.TestDomain.People.Events;
using CascadeEsdm.TestDomain.People.Policies;
using CascadeEsdm.WriteModel.CommandHandling;
using CascadeEsdm.WriteModel.Composition;
using CascadeEsdm.WriteModel.Exceptions;
using CascadeEsdm.WriteModel.Hydration;
using CascadeEsdm.WriteModel.Policies;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.Composition;

public class AssemblyScanningBuilderTests
{
    [Fact]
    public void AddCommandsFromAssembly_RegistersHandlersAndExecutorsForDiscoveredCommands()
    {
        var services = new ServiceCollection();
        var builder = new CommandExecutorBuilder(services);

        var result = builder.AddCommandsFromAssembly<PersonAggregate>();

        result.Should().BeSameAs(builder);
        services.Should().Contain(s =>
            s.ServiceType == typeof(ICommandHandler<AddPerson>) &&
            s.ImplementationType == typeof(CommandHandler<AddPerson, PersonAggregate>));
        services.Should().Contain(s =>
            s.ServiceType == typeof(ICommandExecutor<AddPerson, PersonAggregate>) &&
            s.ImplementationType != null);
#pragma warning disable CS0618
        services.Should().Contain(s =>
            s.ServiceType == typeof(ICommandExecutor<PersonAggregate>) &&
            s.ImplementationFactory != null);
#pragma warning restore CS0618
    }

    [Fact]
    public void AddCommandsFromAssembly_WhenExecutorIsMissing_ThrowsMissingExecutorException()
    {
        var services = new ServiceCollection();
        var builder = new CommandExecutorBuilder(services);

        var act = () => builder.AddCommandsFromAssembly<AssemblyScanningBuilderTests>();

        act.Should().Throw<MissingExecutorException>()
            .Which.MissingExecutors.Should().NotBeEmpty();
    }

    [Fact]
    public void AddEventAppliersFromAssembly_RegistersDiscoveredAppliersAndAggregateCompatibilityInterfaces()
    {
        var services = new ServiceCollection();
        var builder = new EventApplierBuilder(services);

        var result = builder.AddEventAppliersFromAssembly<PersonAggregate>();

        result.Should().BeSameAs(builder);
        services.Should().Contain(s =>
            s.ServiceType == typeof(IEventApplier<PersonAdded, PersonAggregate>) &&
            s.ImplementationType != null);
        services.Should().Contain(s =>
            s.ServiceType == typeof(IEventApplier<PersonAggregate>) &&
            s.ImplementationFactory != null);
    }

    [Fact]
    public void AddPoliciesFromNamespace_RegistersPoliciesUnderTheExampleTypeNamespace()
    {
        var services = new ServiceCollection();
        var builder = new PolicyBuilder(services);

        var result = builder.AddPoliciesFromNamespace<PersonEatenRemovesPersonPolicy>();

        result.Should().BeSameAs(builder);
        services.Should().Contain(s => s.ServiceType == typeof(PersonEatenRemovesPersonPolicy));
        var registers = services.Where(s => s.ServiceType == typeof(PolicyRegister))
            .Select(s => s.ImplementationInstance)
            .OfType<PolicyRegister>()
            .ToList();
        registers.Should().Contain(r => r.PolicyType == typeof(PersonEatenRemovesPersonPolicy));
    }

    [Fact]
    public void AddPoliciesFromAssembly_RegistersPoliciesDiscoveredInTheAssembly()
    {
        var services = new ServiceCollection();
        var builder = new PolicyBuilder(services, "orders");

        var result = builder.AddPoliciesFromAssembly<PersonEatenRemovesPersonPolicy>();

        result.Should().BeSameAs(builder);
        services.Should().Contain(s => s.ServiceType == typeof(PersonEatenRemovesPersonPolicy));
        var registers = services.Where(s => s.ServiceType == typeof(PolicyRegister))
            .Select(s => s.ImplementationInstance)
            .OfType<PolicyRegister>()
            .ToList();
        registers.Should().Contain(r =>
            r.Key == "orders" && r.PolicyType == typeof(PersonEatenRemovesPersonPolicy));
    }
}
