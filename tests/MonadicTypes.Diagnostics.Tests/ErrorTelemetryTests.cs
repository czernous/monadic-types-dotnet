using System.Diagnostics;

namespace MonadicTypes.Tests;

public class ErrorTelemetryTests
{
    [Fact]
    public void Record_IsANoOpWithoutAnActivity() =>
        Assert.Null(Record.Exception(static () => ErrorTelemetry.Record(activity: null, error: null)));

    [Fact]
    public void Record_ExpectedErrorPreservesSpanStatus()
    {
        using Activity activity = new("request");
        _ = activity.Start();

        ErrorTelemetry.Record(activity, Error.Validation("INVALID", "Invalid input"));

        Assert.Equal(ActivityStatusCode.Unset, activity.Status);
        ActivityEvent errorEvent = Assert.Single(activity.Events);
        Assert.Equal("error", errorEvent.Name);
        Assert.Contains(activity.Tags, tag =>
            string.Equals(tag.Key, "error.type", StringComparison.Ordinal)
            && string.Equals(tag.Value, "INVALID", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(400)]
    [InlineData(409)]
    [InlineData(499)]
    public void Record_AutomaticLeavesACustomClientErrorUnmarked(int status)
    {
        using Activity activity = new("request");
        _ = activity.Start();

        ErrorTelemetry.Record(activity, Error.Custom(status, "ORDER_CONFLICT", "The order changed."));

        Assert.Equal(ActivityStatusCode.Unset, activity.Status);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(503)]
    [InlineData(599)]
    [InlineData(399)]
    [InlineData(600)]
    [InlineData(10_001)]
    public void Record_AutomaticMarksEveryOtherCustomError(int numericType)
    {
        using Activity activity = new("request");
        _ = activity.Start();

        ErrorTelemetry.Record(activity, Error.Custom(numericType, "VENDOR_REJECTED", "The vendor rejected it."));

        Assert.Equal(ActivityStatusCode.Error, activity.Status);
    }

    [Fact]
    public void Record_UnexpectedExceptionMarksSpanAndAddsExceptionEvent()
    {
        using Activity activity = new("request");
        _ = activity.Start();
        InvalidOperationException cause = new("database unavailable");

        ErrorTelemetry.Record(activity, Error.Unexpected(cause));

        Assert.Equal(ActivityStatusCode.Error, activity.Status);
        ActivityEvent exceptionEvent = Assert.Single(activity.Events);
        Assert.Equal("exception", exceptionEvent.Name);
        Assert.Contains(exceptionEvent.Tags, tag =>
            string.Equals(tag.Key, "exception.type", StringComparison.Ordinal)
            && tag.Value is string value
            && string.Equals(value, cause.GetType().FullName, StringComparison.Ordinal));
    }

    [Fact]
    public void Record_StatusPolicyCanPreserveUnexpectedSpanStatus()
    {
        using Activity activity = new("request");
        _ = activity.Start();

        ErrorTelemetry.Record(
            activity,
            Error.Unexpected("failed"),
            ErrorActivityStatusPolicy.Preserve);

        Assert.Equal(ActivityStatusCode.Unset, activity.Status);
    }

    [Fact]
    public void Record_DefaultPolicyOmitsPrivateMessage()
    {
        using Activity activity = new("request");
        _ = activity.Start();

        ErrorTelemetry.Record(activity, Error.Failure("PRIVATE", "secret"));

        Assert.DoesNotContain(activity.Tags, tag => string.Equals(tag.Key, "error.message", StringComparison.Ordinal));
    }

    [Fact]
    public void Record_DefaultPolicyIncludesPublicMessage()
    {
        using Activity activity = new("request");
        _ = activity.Start();

        ErrorTelemetry.Record(activity, Error.Validation("INVALID", "bad input"));

        Assert.Contains(activity.Tags, tag =>
            string.Equals(tag.Key, "error.message", StringComparison.Ordinal)
            && string.Equals(tag.Value, "bad input", StringComparison.Ordinal));
    }

    [Fact]
    public void Record_IncludePolicyIncludesPrivateMessage()
    {
        using Activity activity = new("request");
        _ = activity.Start();

        ErrorTelemetry.Record(
            activity,
            Error.Failure("PRIVATE", "secret"),
            ErrorActivityStatusPolicy.Automatic,
            ErrorTelemetryMessagePolicy.Include);

        Assert.Contains(activity.Tags, tag =>
            string.Equals(tag.Key, "error.message", StringComparison.Ordinal)
            && string.Equals(tag.Value, "secret", StringComparison.Ordinal));
    }

    [Fact]
    public void Record_OmitPolicyOmitsPublicMessage()
    {
        using Activity activity = new("request");
        _ = activity.Start();

        ErrorTelemetry.Record(
            activity,
            Error.Validation("INVALID", "bad input"),
            ErrorActivityStatusPolicy.Automatic,
            ErrorTelemetryMessagePolicy.Omit);

        Assert.DoesNotContain(activity.Tags, tag => string.Equals(tag.Key, "error.message", StringComparison.Ordinal));
    }

    [Fact]
    public void Record_MessagePolicyDoesNotSuppressRetainedException()
    {
        using Activity activity = new("request");
        _ = activity.Start();
        InvalidOperationException cause = new("database unavailable");

        ErrorTelemetry.Record(
            activity,
            Error.Unexpected(cause),
            ErrorActivityStatusPolicy.Automatic,
            ErrorTelemetryMessagePolicy.Omit);

        ActivityEvent exceptionEvent = Assert.Single(activity.Events);
        Assert.Equal("exception", exceptionEvent.Name);
        Assert.Contains(exceptionEvent.Tags, tag => string.Equals(tag.Key, "exception.type", StringComparison.Ordinal));
    }

    [Fact]
    public void Record_RejectsInvalidMessagePolicyOnSampledActivity()
    {
        using Activity activity = new("request");
        _ = activity.Start();

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => ErrorTelemetry.Record(
            activity,
            Error.Failure("PRIVATE", "secret"),
            ErrorActivityStatusPolicy.Automatic,
            (ErrorTelemetryMessagePolicy)255));
    }
}
