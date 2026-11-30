using PharmaFlow.Api.Models;
using PharmaFlow.Api.Repositories;

namespace PharmaFlow.Api.DomainServices;

public class RegistrationService
{
    private readonly RegistrationRepository _repository;
    public RegistrationService(RegistrationRepository repository) => _repository = repository;

    public Task<Guid> CreateAsync(Registration registration)
    {
        registration.Status = "PENDING";
        registration.SubmissionAttempt = registration.SubmissionAttempt <= 0 ? (short)1 : registration.SubmissionAttempt;
        registration.DecidedAt = null;
        registration.DecidedByUserId = null;
        return _repository.CreateAsync(registration);
    }

    public Task<List<Registration>> GetAllAsync() => _repository.GetAllAsync();

    public Task<bool> DecideAsync(Registration registration, bool approved, Guid adminUserId, string? remark)
    {
        registration.Status = approved ? "APPROVED" : "REJECTED";
        registration.AdminRemark = remark;
        registration.DecidedAt = DateTime.UtcNow;
        registration.DecidedByUserId = adminUserId;
        return _repository.UpdateAsync(registration);
    }

    public Task<bool> DeleteAsync(Guid id) => _repository.DeleteAsync(id);
}
