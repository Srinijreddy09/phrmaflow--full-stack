using PharmaFlow.Api.Models;
using PharmaFlow.Api.Repositories;

namespace PharmaFlow.Api.DomainServices;

public class RatingService
{
    private readonly RatingRepository _repository;
    public RatingService(RatingRepository repository) => _repository = repository;

    public Task<Guid> CreateAsync(Rating rating)
    {
        if (rating.Score < 1 || rating.Score > 5) throw new ArgumentException("Rating score must be between 1 and 5.");
        return _repository.CreateAsync(rating);
    }

    public Task<List<Rating>> GetAllAsync() => _repository.GetAllAsync();

    public Task<bool> UpdateAsync(Rating rating)
    {
        if (rating.Score < 1 || rating.Score > 5) throw new ArgumentException("Rating score must be between 1 and 5.");
        return _repository.UpdateAsync(rating);
    }

    public Task<bool> DeleteAsync(Guid id) => _repository.DeleteAsync(id);
}
