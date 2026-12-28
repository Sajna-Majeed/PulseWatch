namespace PulseWatch.Application.Common.Exceptions;

public abstract class ApplicationExceptionBase : Exception
{
    protected ApplicationExceptionBase(string message)
        : base(message)
    {
    }

    public abstract int StatusCode { get; }
    public virtual IReadOnlyList<string> Errors { get; } = [];
}
