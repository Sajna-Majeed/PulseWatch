namespace PulseWatch.Application.Common.Exceptions;

public sealed class ConflictException : ApplicationExceptionBase
{
    public ConflictException(string message)
        : base(message)
    {
    }

    public override int StatusCode => 409;
}
