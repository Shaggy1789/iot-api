using System.Collections;

namespace SIGMA_TI_API.Domain.Exceptions;

public class ValidationException : DomainException
{
    public Dictionary<string, string[]> Errors { get; }

    public ValidationException(Dictionary<string, string[]> errors) : base("Validation failed", "VALIDATION_ERROR")
    {
        Errors = errors;
    }

    public ValidationException(string message, Dictionary<string, string[]> errors) : base(message, "VALIDATION_ERROR")
    {
        Errors = errors;
    }
}
