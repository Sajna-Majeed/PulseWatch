namespace PulseWatch.Application.Common.Exceptions;

public sealed class NotFoundException : ApplicationExceptionBase
{
    public NotFoundException(string message)
        : base(message)
    {
    }

    public override int StatusCode => 404;
}
