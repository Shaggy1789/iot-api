namespace SIGMA_TI_API.Domain.Exceptions;

public class NotFoundException : DomainException
{
    public NotFoundException(string message = "Resource not found") : base(message, "NOT_FOUND")
    {
    }
}
