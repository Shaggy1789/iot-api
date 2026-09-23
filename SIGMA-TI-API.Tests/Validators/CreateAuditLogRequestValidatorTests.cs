using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.AuditLogs;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class CreateAuditLogRequestValidatorTests
{
    private readonly CreateAuditLogRequestValidator _validator;

    public CreateAuditLogRequestValidatorTests() => _validator = new CreateAuditLogRequestValidator();

    [Fact]
    public void ValidRequest_ShouldBeValid()
    {
        var request = new CreateAuditLogRequest { UserId = 1, Action = "Test", EntityType = "Device", EntityId = 1 };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void MissingUserId_ShouldHaveValidationError()
    {
        var request = new CreateAuditLogRequest { UserId = 0, Action = "Test", EntityType = "Device", EntityId = 1 };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.UserId);
    }
}
