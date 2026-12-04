using System.Globalization;
using System.Runtime.CompilerServices;

namespace MonadicTypes.Tests;

public class ErrorTests
{
    [Fact]
    public void Equality_UsesSemanticFieldsAndCauseIdentity()
    {
        InvalidOperationException cause = new("retained cause");
        Error first = Error.Unavailable(
            "STORE_UNAVAILABLE",
            "Public message differs from the cause.",
            isMessagePublic: true,
            cause);
        Error equal = Error.Unavailable(
            new string("STORE_UNAVAILABLE".AsSpan()),
            new string("Public message differs from the cause.".AsSpan()),
            isMessagePublic: true,
            cause);
        Error differentCause = Error.Unavailable(
            "STORE_UNAVAILABLE",
            "Public message differs from the cause.",
            isMessagePublic: true,
            new InvalidOperationException("retained cause"));

        Assert.Equal(first, equal);
        Assert.True(first == equal);
        Assert.Equal(first.GetHashCode(), equal.GetHashCode());
        Assert.NotEqual(first, differentCause);
    }

    [Fact]
    public void BindWidened_ConvertsOnlyContinuationFailure()
    {
        Result<int, Error> source = Result<int, Error>.Ok(42);

        Result<long, Error> result = source.BindWidened(
            static value => Result<long, DomainError>.Fail(new DomainError(string.Create(CultureInfo.InvariantCulture, $"E{value}"))));

        Assert.Equal("E42", result.Error.Code);
    }

    [Fact]
    public void BindWidened_WithCallerState_PassesStateAndConvertsOnlyContinuationFailure()
    {
        Result<int, Error> source = Result<int, Error>.Ok(42);

        Result<long, Error> result = source.BindWidened(
            "E",
            static (value, prefix) => Result<long, DomainError>.Fail(new DomainError(string.Create(CultureInfo.InvariantCulture, $"{prefix}{value}"))));
        Result<long, Error> skipped = Result<int, Error>.Fail(Error.NotFound("MISSING", "Missing.")).BindWidened(
            "E",
            static (value, _) => Result<long, DomainError>.Ok(value));

        Assert.Equal("E42", result.Error.Code);
        Assert.Equal("MISSING", skipped.Error.Code);
    }

    [Fact]
    public void ResultStoresErrorAsOneReferenceOnSuccess() => Assert.Equal(IntPtr.Size, Unsafe.SizeOf<Error>());

    [Fact]
    public void Constructor_RequiresCodeAndMessage()
    {
        _ = Assert.Throws<ArgumentException>(() => new Error("", "message"));
        _ = Assert.Throws<ArgumentNullException>(() => new Error("CODE", null!));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Error(ErrorType.Uninitialized, "CODE", "message"));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Error(ErrorType.Custom, "CODE", "message"));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Error((ErrorType)byte.MaxValue, "CODE", "message"));
    }

    [Theory]
    [InlineData(ErrorType.PaymentRequired)]
    [InlineData(ErrorType.NotAcceptable)]
    [InlineData(ErrorType.RequestTimeout)]
    [InlineData(ErrorType.Gone)]
    [InlineData(ErrorType.PreconditionFailed)]
    [InlineData(ErrorType.ContentTooLarge)]
    [InlineData(ErrorType.UnsupportedMediaType)]
    [InlineData(ErrorType.UnprocessableContent)]
    [InlineData(ErrorType.Locked)]
    [InlineData(ErrorType.PreconditionRequired)]
    [InlineData(ErrorType.BadGateway)]
    [InlineData(ErrorType.NotImplemented)]
    public void Constructor_AcceptsEveryFocusedCategory(ErrorType type)
    {
        Error error = new(type, "TEST", "message", isMessagePublic: true);

        Assert.Equal(type, error.Type);
        Assert.Equal((int)type, error.NumericType);
        Assert.Equal("TEST", error.Code);
        Assert.Equal("message", error.Message);
        Assert.True(error.IsMessagePublic);
    }

    [Fact]
    public void TryFormat_WritesWithoutCreatingAString()
    {
        Error error = Error.Validation("invalid value");
        Span<char> destination = stackalloc char[64];

        bool formatted = error.TryFormat(destination, out int written, default, provider: null);

        Assert.True(formatted);
        Assert.Equal("[VALIDATION_FAILURE] invalid value", destination[..written]);
    }

    [Fact]
    public void TryFormat_ReturnsFalseWhenDestinationIsTooSmall()
    {
        Error error = Error.IO("failed");
        Span<char> destination = stackalloc char[4];

        Assert.False(error.TryFormat(destination, out int written, default, provider: null));
        Assert.Equal(0, written);
    }

    [Fact]
    public void ToString_UsesGeneralFormat()
    {
        Error error = Error.System("unavailable");

        Assert.Equal("[SYSTEM_FAILURE] unavailable", error.ToString());
        Assert.Equal(
            error.ToString(),
            error.ToString("G", System.Globalization.CultureInfo.InvariantCulture));
        _ = Assert.Throws<FormatException>(() => error.ToString("X", formatProvider: null));
    }

    [Fact]
    public void Unexpected_RetainsCauseWithoutMakingMessagePublic()
    {
        InvalidOperationException cause = new("database unavailable");

        Error error = Error.Unexpected(cause);

        Assert.Equal(ErrorType.Unexpected, error.Type);
        Assert.Same(cause, error.Cause);
        Assert.False(error.IsMessagePublic);
    }

    [Fact]
    public void Constructor_PreservesCustomMessageAndCause()
    {
        InvalidOperationException cause = new("internal detail");

        Error error = new(ErrorType.Unexpected, "PUBLIC_CODE", "safe detail", cause: cause);

        Assert.Equal("safe detail", error.Message);
        Assert.Same(cause, error.Cause);
    }

    [Fact]
    public void CategoryFactory_PreservesCauseWithoutChangingClassification()
    {
        TimeoutException cause = new("gateway timeout");

        Error error = Error.Unavailable(
            "PAYMENT_UNAVAILABLE",
            "Payment is temporarily unavailable.",
            cause: cause);

        Assert.Equal(ErrorType.Unavailable, error.Type);
        Assert.Same(cause, error.Cause);
        Assert.False(error.IsMessagePublic);
    }

    [Fact]
    public void IoAndSystemFactoriesSupportCustomCodesAndRetainedCauses()
    {
        IOException ioCause = new("disk failure");
        InvalidOperationException systemCause = new("runtime failure");

        Error io = Error.IO("FILE_READ_FAILED", "Unable to read file.", cause: ioCause);
        Error system = Error.System(
            "SUBSYSTEM_FAILED",
            "A subsystem failed.",
            isMessagePublic: true,
            cause: systemCause);

        Assert.Equal(ErrorType.Failure, io.Type);
        Assert.Equal("FILE_READ_FAILED", io.Code);
        Assert.Same(ioCause, io.Cause);
        Assert.Equal(ErrorType.Unexpected, system.Type);
        Assert.Equal("SUBSYSTEM_FAILED", system.Code);
        Assert.True(system.IsMessagePublic);
        Assert.Same(systemCause, system.Cause);
    }

    [Fact]
    public void Custom_PreservesApplicationDefinedNumericType()
    {
        Error error = Error.Custom(1001, "PAYMENT_DECLINED", "Payment declined", isMessagePublic: true);

        Assert.Equal(ErrorType.Custom, error.Type);
        Assert.Equal(1001, error.NumericType);
        Assert.True(error.IsMessagePublic);
    }

    [Fact]
    public void ThrowCause_PreservesOriginalExceptionAndStack()
    {
        Error error;
        try
        {
            ThrowOriginalException();
            throw new Xunit.Sdk.XunitException("Expected exception was not thrown.");
        }
        catch (InvalidOperationException cause)
        {
            error = Error.Unexpected(cause);
        }

        InvalidOperationException rethrown = Assert.Throws<InvalidOperationException>(error.ThrowCause);

        Assert.Same(error.Cause, rethrown);
        Assert.Contains(nameof(ThrowOriginalException), rethrown.StackTrace, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ErrorType.Failure, true)]
    [InlineData(ErrorType.Unexpected, true)]
    [InlineData(ErrorType.Unavailable, true)]
    [InlineData(ErrorType.Timeout, true)]
    [InlineData(ErrorType.BadGateway, true)]
    [InlineData(ErrorType.NotImplemented, true)]
    [InlineData(ErrorType.Validation, false)]
    [InlineData(ErrorType.Conflict, false)]
    [InlineData(ErrorType.NotFound, false)]
    [InlineData(ErrorType.Unauthorized, false)]
    [InlineData(ErrorType.Forbidden, false)]
    [InlineData(ErrorType.RateLimited, false)]
    [InlineData(ErrorType.Cancelled, false)]
    [InlineData(ErrorType.PaymentRequired, false)]
    [InlineData(ErrorType.NotAcceptable, false)]
    [InlineData(ErrorType.RequestTimeout, false)]
    [InlineData(ErrorType.Gone, false)]
    [InlineData(ErrorType.PreconditionFailed, false)]
    [InlineData(ErrorType.ContentTooLarge, false)]
    [InlineData(ErrorType.UnsupportedMediaType, false)]
    [InlineData(ErrorType.UnprocessableContent, false)]
    [InlineData(ErrorType.Locked, false)]
    [InlineData(ErrorType.PreconditionRequired, false)]
    public void IsFaultIsTrueOnlyForAServerSideCategory(ErrorType type, bool fault) =>
        Assert.Equal(fault, new Error(type, "CODE", "message").IsFault);

    [Theory]
    [InlineData(400, false)]
    [InlineData(422, false)]
    [InlineData(499, false)]
    [InlineData(500, true)]
    [InlineData(503, true)]
    [InlineData(1000, true)]
    public void ACustomErrorIsAFaultUnlessItsStatusIsAClientError(int numericType, bool fault) =>
        Assert.Equal(fault, Error.Custom(numericType, "CODE", "message").IsFault);

    [Fact]
    public void EveryCategoryIsClassified() =>
        Assert.Equal(25, Enum.GetValues<ErrorType>().Length);

    private static void ThrowOriginalException() => throw new InvalidOperationException("failure");

    private readonly record struct DomainError(string Code) : IErrorConvertible<Error>
    {
        public Error ToError() => Error.Failure(Code, "Domain failure");
    }
}
