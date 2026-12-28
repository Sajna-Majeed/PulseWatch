namespace PulseWatch.Application.Common.Exceptions;

public sealed class ValidationException : ApplicationExceptionBase
{
    public ValidationException(IReadOnlyList<string> errors)
        : base("The request is invalid.")
    {
        Errors = errors;
    }

    public override int StatusCode => 400;
    public override IReadOnlyList<string> Errors { get; }
}
