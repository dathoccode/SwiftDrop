using Shouldly;
using SwiftDrop.SharedKernel.Primitives;

namespace SwiftDrop.UnitTests.SharedKernel;

public sealed class EntityTests
{
    private sealed record DummyOrderCreatedEvent(Guid Id, DateTime OccurredOnUtc, Guid OrderId) : IDomainEvent;

    private sealed class DummyEntity : Entity<Guid>
    {
        public DummyEntity(Guid id) : base(id)
        {
        }

        public void TriggerEvent() =>
            RaiseDomainEvent(new DummyOrderCreatedEvent(Guid.NewGuid(), DateTime.UtcNow, Id));
    }

    [Fact]
    public void RaiseDomainEvent_ShouldAddEventAndClearShouldEmptyList()
    {
        // Arrange
        var entity = new DummyEntity(Guid.NewGuid());

        // Act 1: Ghi sự kiện
        entity.TriggerEvent();

        // Assert 1: Phải có đúng 1 sự kiện vừa ghi
        entity.DomainEvents.Count.ShouldBe(1);
        entity.DomainEvents.Single().ShouldBeOfType<DummyOrderCreatedEvent>();

        // Act 2: Xóa sổ sự kiện sau khi đã phát đi
        entity.ClearDomainEvents();

        // Assert 2: Danh sách phải trống
        entity.DomainEvents.ShouldBeEmpty();
    }
}