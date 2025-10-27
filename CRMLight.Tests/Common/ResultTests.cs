using CRMLight.Core.Common;
using Xunit;

namespace CRMLight.Tests.Common;

public class ResultTests
{
    [Fact]
    public void Success_CreatesSuccessfulResult()
    {
        // Arrange & Act
        var result = Result<int>.Success(42);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(42, result.Value);
        Assert.Null(result.Error);
        Assert.Null(result.Exception);
    }

    [Fact]
    public void Failure_CreatesFailedResult()
    {
        // Arrange & Act
        var result = Result<int>.Failure("Something went wrong");

        // Assert
        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(0, result.Value);
        Assert.Equal("Something went wrong", result.Error);
        Assert.Null(result.Exception);
    }

    [Fact]
    public void Failure_WithException_StoresException()
    {
        // Arrange
        var exception = new InvalidOperationException("Test exception");

        // Act
        var result = Result<int>.Failure("Operation failed", exception);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Operation failed", result.Error);
        Assert.Same(exception, result.Exception);
    }

    [Fact]
    public void Match_ExecutesSuccessAction_WhenSuccessful()
    {
        // Arrange
        var result = Result<int>.Success(42);
        var successCalled = false;
        var failureCalled = false;

        // Act
        result.Match(
            value => { successCalled = true; Assert.Equal(42, value); },
            error => { failureCalled = true; });

        // Assert
        Assert.True(successCalled);
        Assert.False(failureCalled);
    }

    [Fact]
    public void Match_ExecutesFailureAction_WhenFailed()
    {
        // Arrange
        var result = Result<int>.Failure("Error message");
        var successCalled = false;
        var failureCalled = false;

        // Act
        result.Match(
            value => { successCalled = true; },
            error => { failureCalled = true; Assert.Equal("Error message", error); });

        // Assert
        Assert.False(successCalled);
        Assert.True(failureCalled);
    }

    [Fact]
    public void Map_TransformsSuccessValue()
    {
        // Arrange
        var result = Result<int>.Success(42);

        // Act
        var mapped = result.Map(x => x * 2);

        // Assert
        Assert.True(mapped.IsSuccess);
        Assert.Equal(84, mapped.Value);
    }

    [Fact]
    public void Map_PropagatesFailure()
    {
        // Arrange
        var result = Result<int>.Failure("Original error");

        // Act
        var mapped = result.Map(x => x * 2);

        // Assert
        Assert.True(mapped.IsFailure);
        Assert.Equal("Original error", mapped.Error);
    }

    [Fact]
    public void Map_CatchesExceptionInMapper()
    {
        // Arrange
        var result = Result<int>.Success(42);

        // Act
        var mapped = result.Map<int>(x => throw new InvalidOperationException("Mapper failed"));

        // Assert
        Assert.True(mapped.IsFailure);
        Assert.Contains("Mapping failed", mapped.Error);
        Assert.NotNull(mapped.Exception);
    }

    [Fact]
    public void ValueOrThrow_ReturnsValue_WhenSuccessful()
    {
        // Arrange
        var result = Result<int>.Success(42);

        // Act
        var value = result.ValueOrThrow();

        // Assert
        Assert.Equal(42, value);
    }

    [Fact]
    public void ValueOrThrow_ThrowsException_WhenFailed()
    {
        // Arrange
        var result = Result<int>.Failure("Error occurred");

        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() => result.ValueOrThrow());
        Assert.Equal("Error occurred", exception.Message);
    }

    [Fact]
    public void ValueOrDefault_ReturnsValue_WhenSuccessful()
    {
        // Arrange
        var result = Result<int>.Success(42);

        // Act
        var value = result.ValueOrDefault(100);

        // Assert
        Assert.Equal(42, value);
    }

    [Fact]
    public void ValueOrDefault_ReturnsDefault_WhenFailed()
    {
        // Arrange
        var result = Result<int>.Failure("Error");

        // Act
        var value = result.ValueOrDefault(100);

        // Assert
        Assert.Equal(100, value);
    }

    [Fact]
    public void NonGenericResult_Success_CreatesSuccessfulResult()
    {
        // Act
        var result = Result.Success();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Null(result.Error);
    }

    [Fact]
    public void NonGenericResult_Failure_CreatesFailedResult()
    {
        // Act
        var result = Result.Failure("Operation failed");

        // Assert
        Assert.True(result.IsFailure);
        Assert.False(result.IsSuccess);
        Assert.Equal("Operation failed", result.Error);
    }

    [Fact]
    public void NonGenericResult_Match_ExecutesCorrectAction()
    {
        // Arrange
        var successResult = Result.Success();
        var failureResult = Result.Failure("Error");
        var successCalled = false;
        var failureCalled = false;

        // Act
        successResult.Match(() => successCalled = true, _ => { });
        failureResult.Match(() => { }, _ => failureCalled = true);

        // Assert
        Assert.True(successCalled);
        Assert.True(failureCalled);
    }

    [Fact]
    public void NonGenericResult_WithValue_CreatesGenericResult()
    {
        // Arrange
        var result = Result.Success();

        // Act
        var genericResult = result.WithValue(42);

        // Assert
        Assert.True(genericResult.IsSuccess);
        Assert.Equal(42, genericResult.Value);
    }

    [Fact]
    public void NonGenericResult_WithValue_PropagatesFailure()
    {
        // Arrange
        var result = Result.Failure("Error");

        // Act
        var genericResult = result.WithValue(42);

        // Assert
        Assert.True(genericResult.IsFailure);
        Assert.Equal("Error", genericResult.Error);
    }
}
