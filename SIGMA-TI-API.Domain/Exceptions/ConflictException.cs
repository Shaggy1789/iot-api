namespace SIGMA_TI_API.Domain.Exceptions;

public class ConflictException : DomainException
{
    public ConflictException(string message = "A conflict occurred") : base(message, "CONFLICT")
    {
    }
}
