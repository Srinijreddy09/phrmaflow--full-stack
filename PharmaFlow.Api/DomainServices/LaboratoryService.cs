using PharmaFlow.Api.Models;
using PharmaFlow.Api.Repositories;

namespace PharmaFlow.Api.DomainServices;

public class LaboratoryService
{
    private readonly LaboratoryRepository _repository;
    public LaboratoryService(LaboratoryRepository repository) => _repository = repository;

    public Task<Guid> CreateAsync(Laboratory laboratory)
    {
        if (string.IsNullOrWhiteSpace(laboratory.Name)) 
        throw new ArgumentException("Laboratory name is required.");
        laboratory.Type = laboratory.Type.Trim().ToUpperInvariant();
        if (laboratory.Type is not ("REQUESTER" or "PROVIDER")) 
        throw new ArgumentException("Laboratory type must be REQUESTER or PROVIDER.");
        laboratory.Status = string.IsNullOrWhiteSpace(laboratory.Status) ? "ACTIVE" : laboratory.Status.Trim().ToUpperInvariant();
        return _repository.CreateAsync(laboratory);
    }

    public Task<List<Laboratory>> GetAllAsync() => _repository.GetAllAsync();
    public Task<bool> UpdateAsync(Laboratory laboratory) => _repository.UpdateAsync(laboratory);
    public Task<bool> DeleteAsync(Guid id) => _repository.DeleteAsync(id);
}
