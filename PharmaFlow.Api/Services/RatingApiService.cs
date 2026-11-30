using Microsoft.EntityFrameworkCore;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Data;
using PharmaFlow.Api.Models;
using PharmaFlow.Api.DomainServices;

namespace PharmaFlow.Api.Services;

public sealed class RatingApiService(
    AppDbContext db,
    RatingService ratingService) : IRatingApiService
{
    private sealed record RatingView(
        Rating Rating,
        Guid RequesterLaboratoryId,
        Guid ProviderLaboratoryId,
        Guid ServiceId,
        string RequesterLaboratoryName,
        string ProviderLaboratoryName,
        string ServiceName);

    public async Task<IReadOnlyList<RatingResponse>> GetRatingsAsync(
        Guid? laboratoryId,
        Guid? serviceId,
        CancellationToken cancellationToken)
    {
        var rows = await RatingViews(laboratoryId: laboratoryId, serviceId: serviceId)
            .ToListAsync(cancellationToken);
        return rows
            .OrderByDescending(item => item.Rating.CreatedAt)
            .Select(ToResponse)
            .ToArray();
    }

    public async Task<RatingResponse> CreateRatingAsync(
        Guid requesterLaboratoryId,
        CreateRatingRequest request,
        CancellationToken cancellationToken)
    {
        var eligible = await db.Bookings.AnyAsync(
            booking => booking.Id == request.BookingId &&
                       booking.RequesterLaboratoryId == requesterLaboratoryId &&
                       booking.Status == "SERVICE_COMPLETED",
            cancellationToken);
        if (!eligible)
            throw new InvalidOperationException("Ratings can be submitted only for your completed bookings.");

        if (await db.Ratings.AnyAsync(item => item.BookingId == request.BookingId, cancellationToken))
            throw new InvalidOperationException("A rating has already been submitted for this booking.");

        var rating = new Rating
        {
            BookingId = request.BookingId,
            Score = request.Score,
            Comment = request.Comment
        };
        cancellationToken.ThrowIfCancellationRequested();
        var id = await ratingService.CreateAsync(rating);

        var view = await RatingViews(ratingId: id).SingleAsync(cancellationToken);
        return ToResponse(view);
    }

    public async Task<RatingResponse?> GetRatingAsync(
        Guid ratingId,
        CancellationToken cancellationToken)
    {
        var view = await RatingViews(ratingId: ratingId)
            .SingleOrDefaultAsync(cancellationToken);
        return view is null ? null : ToResponse(view);
    }

    private IQueryable<RatingView> RatingViews(
        Guid? ratingId = null,
        Guid? laboratoryId = null,
        Guid? serviceId = null)
    {
        var ratings = db.Ratings.AsNoTracking().AsQueryable();
        if (ratingId.HasValue)
            ratings = ratings.Where(rating => rating.Id == ratingId.Value);
        if (laboratoryId.HasValue)
        {
            var id = laboratoryId.Value;
            ratings = ratings.Where(rating => db.Bookings.Any(booking =>
                booking.Id == rating.BookingId &&
                (booking.RequesterLaboratoryId == id ||
                 db.Services.Any(service =>
                     service.Id == booking.ServiceId &&
                     db.Equipment.Any(equipment =>
                         equipment.Id == service.EquipmentId &&
                         equipment.LaboratoryId == id)))));
        }
        if (serviceId.HasValue)
        {
            var id = serviceId.Value;
            ratings = ratings.Where(rating => db.Bookings.Any(
                booking => booking.Id == rating.BookingId && booking.ServiceId == id));
        }

        return from rating in ratings
           join booking in db.Bookings.AsNoTracking()
               on rating.BookingId equals booking.Id
           join requester in db.Laboratories.AsNoTracking()
               on booking.RequesterLaboratoryId equals requester.Id
           join service in db.Services.AsNoTracking()
               on booking.ServiceId equals service.Id
           join equipment in db.Equipment.AsNoTracking()
               on service.EquipmentId equals equipment.Id
           join provider in db.Laboratories.AsNoTracking()
               on equipment.LaboratoryId equals provider.Id
           select new RatingView(
               rating,
               requester.Id,
               provider.Id,
               service.Id,
               requester.Name,
               provider.Name,
               service.Name);
    }

    private static RatingResponse ToResponse(RatingView view)
        => new(
            view.Rating.Id,
            view.Rating.BookingId,
            view.RequesterLaboratoryId,
            view.ProviderLaboratoryId,
            view.ServiceId,
            view.RequesterLaboratoryName,
            view.ProviderLaboratoryName,
            view.ServiceName,
            view.Rating.Score,
            view.Rating.Comment,
            ApiDateTime.ToOffset(view.Rating.CreatedAt));
}
