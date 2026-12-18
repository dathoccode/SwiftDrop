using Shouldly;
using SwiftDrop.SharedKernel.Primitives;

namespace SwiftDrop.UnitTests.SharedKernel;

public sealed class ResultTests
{
    [Fact]
    public void Success_ShouldCreateSuccessfulResultWithNoError()
    {
        // Act
        var result = Result.Success();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.IsFailure.ShouldBeFalse();
        result.Error.ShouldBe(Error.None);
    }

    [Fact]
    public void Failure_ShouldCreateFailedResultWithProvidedError()
    {
        // Arrange
        var error = Error.Validation("Order.Invalid", "Khối lượng đơn hàng phải lớn hơn 0.");

        // Act
        var result = Result.Failure(error);

        // Assert
        result.IsSuccess.ShouldBeFalse();
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(error);
    }

    [Fact]
    public void GenericSuccess_ShouldReturnTypedValue()
    {
        // Act
        var result = Result.Success(42);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
    }

    [Fact]
    public void GenericFailure_AccessingValue_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var error = Error.NotFound("Order.NotFound", "Không tìm thấy đơn hàng.");
        var result = Result.Failure<string>(error);

        // Act & Assert: Cố đọc .Value khi kết quả đang lỗi phải bị chặn bằng exception
        Should.Throw<InvalidOperationException>(() => _ = result.Value);
    }

    [Fact]
    public void ImplicitConversions_FromValueAndError_ShouldProduceExpectedResults()
    {
        // Act: Nhờ implicit operator, không cần gõ Result.Success(...) hay Result.Failure(...)
        Result<string> successResult = "swiftdrop";
        Result<string> failureResult = Error.Conflict("Dispatch.Claimed", "Đơn đã có tài xế nhận.");

        // Assert
        successResult.IsSuccess.ShouldBeTrue();
        successResult.Value.ShouldBe("swiftdrop");

        failureResult.IsFailure.ShouldBeTrue();
        failureResult.Error.Type.ShouldBe(ErrorType.Conflict);
    }
}