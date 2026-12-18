using System.Reflection;
using NetArchTest.Rules;
using Shouldly;
using SwiftDrop.SharedKernel.Primitives;

namespace SwiftDrop.ArchitectureTests;

public sealed class SharedKernelArchitectureTests
{
    private static readonly Assembly SharedKernelAssembly = typeof(Entity<>).Assembly;
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;

    [Fact]
    public void SharedKernel_ShouldNotDependOnInfrastructureOrPresentationFrameworks()
    {
        // Quét mọi class trong SharedKernel: CẤM tuyệt đối phụ thuộc vào DB, Web API, Redis, RabbitMQ
        var result = Types.InAssembly(SharedKernelAssembly)
            .Should()
            .NotHaveDependencyOnAny(
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                "StackExchange.Redis",
                "MassTransit",
                ApiAssembly.GetName().Name!)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void DomainEvents_WhenImplemented_ShouldBeSealedAndEndWithEvent()
    {
        // Quét mọi class cài đặt IDomainEvent: bắt buộc phải có "sealed" và tên kết thúc bằng "Event"
        var domainEventTypes = Types.InAssemblies([SharedKernelAssembly, ApiAssembly])
            .That()
            .ImplementInterface(typeof(IDomainEvent))
            .And()
            .AreClasses()
            .GetTypes()
            .ToList();

        foreach (var eventType in domainEventTypes)
        {
            eventType.IsSealed.ShouldBeTrue($"{eventType.Name} phải có từ khóa sealed.");
            eventType.Name.ShouldEndWith("Event");
        }
    }
}