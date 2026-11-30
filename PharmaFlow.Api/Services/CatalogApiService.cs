using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using PharmaFlow.Api.Contracts;
using PharmaFlow.Api.Data;
using PharmaFlow.Api.Models;
using PharmaFlow.Api.DomainServices;

namespace PharmaFlow.Api.Services;

public sealed class CatalogApiService(
    AppDbContext db,
    LaboratoryService laboratoryService,
    EquipmentService equipmentService,
    IUploadStorage uploadStorage) : ICatalogApiService
{
    public async Task<IReadOnlyList<LaboratoryResponse>> GetLaboratoriesAsync(
        string? search,
        CancellationToken cancellationToken)
    {
        var query = db.Laboratories.AsNoTracking()
            .Where(laboratory => laboratory.Status == "ACTIVE");
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(laboratory =>
                laboratory.Name.Contains(term) ||
                laboratory.City.Contains(term) ||
                laboratory.Type.Contains(term));
        }

        return (await query.OrderBy(laboratory => laboratory.Name).ToListAsync(cancellationToken))
            .Select(ToResponse)
            .ToArray();
    }

    public async Task<LaboratoryResponse?> GetLaboratoryAsync(
        Guid laboratoryId,
        CancellationToken cancellationToken)
    {
        var laboratory = await db.Laboratories.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == laboratoryId && item.Status == "ACTIVE",
                cancellationToken);
        return laboratory is null ? null : ToResponse(laboratory);
    }

    public async Task<LaboratoryResponse> UpdateMyLaboratoryAsync(
        Guid laboratoryId,
        UpdateLaboratoryProfileRequest request,
        CancellationToken cancellationToken)
    {
        var laboratory = await db.Laboratories.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == laboratoryId, cancellationToken)
            ?? throw new KeyNotFoundException("Laboratory not found.");

        laboratory.Name = request.Name.Trim();
        laboratory.Description = request.Description;
        laboratory.PhoneNumber = request.PhoneNumber;
        laboratory.WorkingDays = request.WorkingDays;
        laboratory.OpeningTime = request.OpeningTime;
        laboratory.ClosingTime = request.ClosingTime;

        cancellationToken.ThrowIfCancellationRequested();
        if (!await laboratoryService.UpdateAsync(laboratory))
            throw new KeyNotFoundException("Laboratory not found.");

        var updated = await db.Laboratories.AsNoTracking()
            .SingleAsync(item => item.Id == laboratoryId, cancellationToken);
        return ToResponse(updated);
    }

    public async Task<IReadOnlyList<EquipmentResponse>> GetEquipmentsAsync(
        Guid? laboratoryId,
        bool publicOnly,
        CancellationToken cancellationToken)
    {
        var query = db.Equipment.AsNoTracking().AsQueryable();
        if (laboratoryId.HasValue)
            query = query.Where(equipment => equipment.LaboratoryId == laboratoryId.Value);

        if (publicOnly)
        {
            query = query.Where(equipment =>
                equipment.Status == "ACTIVE" &&
                !equipment.IsDraft &&
                db.Laboratories.Any(laboratory =>
                    laboratory.Id == equipment.LaboratoryId &&
                    laboratory.Status == "ACTIVE"));
        }

        return (await query.OrderBy(equipment => equipment.Name).ToListAsync(cancellationToken))
            .Select(ToResponse)
            .ToArray();
    }

    public async Task<EquipmentResponse?> GetEquipmentAsync(
        Guid equipmentId,
        CancellationToken cancellationToken)
    {
        var equipment = await db.Equipment.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == equipmentId &&
                        item.Status == "ACTIVE" &&
                        !item.IsDraft &&
                        db.Laboratories.Any(laboratory =>
                            laboratory.Id == item.LaboratoryId &&
                            laboratory.Status == "ACTIVE"),
                cancellationToken);
        return equipment is null ? null : ToResponse(equipment);
    }

    public async Task<StoredDocument?> GetEquipmentImageAsync(
        Guid equipmentId,
        Guid? ownerLaboratoryId,
        CancellationToken cancellationToken)
    {
        var query = db.Equipment.AsNoTracking()
            .Where(item => item.Id == equipmentId && item.ImageStorageKey != null);
        if (ownerLaboratoryId.HasValue)
        {
            query = query.Where(item => item.LaboratoryId == ownerLaboratoryId.Value);
        }
        else
        {
            query = query.Where(item =>
                item.Status == "ACTIVE" &&
                !item.IsDraft &&
                db.Laboratories.Any(laboratory =>
                    laboratory.Id == item.LaboratoryId &&
                    laboratory.Status == "ACTIVE"));
        }

        var key = await query.Select(item => item.ImageStorageKey)
            .SingleOrDefaultAsync(cancellationToken);
        if (key is null)
            return null;

        var extension = Path.GetExtension(key);
        var contentType = extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => throw new InvalidOperationException("The stored equipment image has an unsupported format.")
        };
        return new StoredDocument(key, Path.GetFileName(key), contentType);
    }

    public async Task<EquipmentResponse> UpdateEquipmentImageAsync(
        Guid laboratoryId,
        Guid equipmentId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(Path.GetFileName(file.FileName));
        if (!new[] { ".jpg", ".jpeg", ".png" }.Contains(extension, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("Equipment images must be JPG, JPEG, or PNG files.");

        var equipment = await db.Equipment.SingleOrDefaultAsync(
            item => item.Id == equipmentId && item.LaboratoryId == laboratoryId,
            cancellationToken) ?? throw new KeyNotFoundException("Equipment not found for this laboratory.");
        var upload = await uploadStorage.StoreAsync(file, cancellationToken);
        var previousKey = equipment.ImageStorageKey;
        try
        {
            equipment.ImageStorageKey = upload.Key;
            equipment.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            uploadStorage.Delete(upload.Key);
            throw;
        }

        if (!string.IsNullOrWhiteSpace(previousKey))
            uploadStorage.Delete(previousKey);

        return ToResponse(equipment);
    }

    public async Task<EquipmentResponse> CreateEquipmentAsync(
        Guid laboratoryId,
        CreateEquipmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await db.Laboratories.AnyAsync(item => item.Id == laboratoryId, cancellationToken))
            throw new KeyNotFoundException("Laboratory not found.");

        var equipment = new Equipment
        {
            LaboratoryId = laboratoryId,
            Name = request.Name.Trim(),
            Model = request.Model,
            Description = request.Description.Trim(),
            Status = "ACTIVE",
            IsDraft = request.IsDraft,
            DraftStep = request.DraftStep,
            PublishedAt = request.IsDraft ? null : DateTime.UtcNow
        };
        cancellationToken.ThrowIfCancellationRequested();
        var id = await equipmentService.CreateEquipmentAsync(equipment);
        var created = await db.Equipment.AsNoTracking()
            .SingleAsync(item => item.Id == id, cancellationToken);
        return ToResponse(created);
    }

    public async Task<EquipmentResponse?> UpdateEquipmentAsync(
        Guid laboratoryId,
        Guid equipmentId,
        UpdateEquipmentRequest request,
        CancellationToken cancellationToken)
    {
        var equipment = await db.Equipment.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == equipmentId && item.LaboratoryId == laboratoryId,
                cancellationToken);
        if (equipment is null)
            return null;

        equipment.Name = request.Name.Trim();
        equipment.Model = request.Model;
        equipment.Description = request.Description.Trim();
        equipment.Status = request.Status.ToUpperInvariant();
        equipment.IsDraft = request.IsDraft;
        equipment.DraftStep = request.DraftStep;
        equipment.PublishedAt = request.IsDraft
            ? null
            : equipment.PublishedAt ?? DateTime.UtcNow;
        cancellationToken.ThrowIfCancellationRequested();
        if (!await equipmentService.UpdateEquipmentAsync(equipment))
            return null;

        var updated = await db.Equipment.AsNoTracking()
            .SingleAsync(item => item.Id == equipmentId, cancellationToken);
        return ToResponse(updated);
    }

    public async Task<bool> DeleteEquipmentAsync(
        Guid laboratoryId,
        Guid equipmentId,
        CancellationToken cancellationToken)
    {
        if (!await db.Equipment.AnyAsync(
                item => item.Id == equipmentId && item.LaboratoryId == laboratoryId,
                cancellationToken))
            return false;

        cancellationToken.ThrowIfCancellationRequested();
        return await equipmentService.DeleteEquipmentAsync(equipmentId);
    }

    public async Task<IReadOnlyList<ServiceResponse>> GetServicesAsync(
        Guid? laboratoryId,
        CancellationToken cancellationToken)
    {
        var query = db.Services.AsNoTracking().AsQueryable();
        if (laboratoryId.HasValue)
        {
            var ownerId = laboratoryId.Value;
            query = query.Where(service => db.Equipment.Any(equipment =>
                equipment.Id == service.EquipmentId &&
                equipment.LaboratoryId == ownerId));
        }
        else
        {
            query = query.Where(service =>
                service.Status == "ACTIVE" &&
                db.Equipment.Any(equipment =>
                    equipment.Id == service.EquipmentId &&
                    equipment.Status == "ACTIVE" &&
                    !equipment.IsDraft &&
                    db.Laboratories.Any(laboratory =>
                        laboratory.Id == equipment.LaboratoryId &&
                        laboratory.Status == "ACTIVE")));
        }

        return (await query.OrderBy(service => service.Name).ToListAsync(cancellationToken))
            .Select(ToResponse)
            .ToArray();
    }

    public async Task<ServiceResponse?> GetServiceAsync(
        Guid serviceId,
        CancellationToken cancellationToken)
    {
        var service = await db.Services.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == serviceId &&
                        item.Status == "ACTIVE" &&
                        db.Equipment.Any(equipment =>
                            equipment.Id == item.EquipmentId &&
                            equipment.Status == "ACTIVE" &&
                            !equipment.IsDraft &&
                            db.Laboratories.Any(laboratory =>
                                laboratory.Id == equipment.LaboratoryId &&
                                laboratory.Status == "ACTIVE")),
                cancellationToken);
        return service is null ? null : ToResponse(service);
    }

    public async Task<ServiceResponse> CreateServiceAsync(
        Guid laboratoryId,
        CreateServiceRequest request,
        CancellationToken cancellationToken)
    {
        if (!await db.Equipment.AnyAsync(
                item => item.Id == request.EquipmentId && item.LaboratoryId == laboratoryId,
                cancellationToken))
            throw new KeyNotFoundException("Equipment not found for this laboratory.");

        var service = new PharmaFlow.Api.Models.Service
        {
            EquipmentId = request.EquipmentId,
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Price = request.Price,
            Currency = request.Currency.Trim().ToUpperInvariant(),
            MinimumSampleQuantity = request.MinimumSampleQuantity,
            SampleUnit = request.SampleUnit.Trim(),
            SampleType = request.SampleType.Trim(),
            EstimatedDuration = request.EstimatedDuration.Trim(),
            Status = "ACTIVE"
        };
        cancellationToken.ThrowIfCancellationRequested();
        var id = await equipmentService.CreateServiceAsync(service);
        var created = await db.Services.AsNoTracking()
            .SingleAsync(item => item.Id == id, cancellationToken);
        return ToResponse(created);
    }

    public async Task<ServiceResponse?> UpdateServiceAsync(
        Guid laboratoryId,
        Guid serviceId,
        UpdateServiceRequest request,
        CancellationToken cancellationToken)
    {
        var service = await db.Services.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == serviceId &&
                        db.Equipment.Any(equipment =>
                            equipment.Id == item.EquipmentId &&
                            equipment.LaboratoryId == laboratoryId),
                cancellationToken);
        if (service is null)
            return null;

        service.Name = request.Name.Trim();
        service.Description = request.Description.Trim();
        service.Price = request.Price;
        service.Currency = request.Currency.Trim().ToUpperInvariant();
        service.MinimumSampleQuantity = request.MinimumSampleQuantity;
        service.SampleUnit = request.SampleUnit.Trim();
        service.SampleType = request.SampleType.Trim();
        service.EstimatedDuration = request.EstimatedDuration.Trim();
        service.Status = request.Status.ToUpperInvariant();
        cancellationToken.ThrowIfCancellationRequested();
        if (!await equipmentService.UpdateServiceAsync(service))
            return null;

        var updated = await db.Services.AsNoTracking()
            .SingleAsync(item => item.Id == serviceId, cancellationToken);
        return ToResponse(updated);
    }

    public async Task<bool> DeleteServiceAsync(
        Guid laboratoryId,
        Guid serviceId,
        CancellationToken cancellationToken)
    {
        if (!await db.Services.AnyAsync(
                item => item.Id == serviceId &&
                        db.Equipment.Any(equipment =>
                            equipment.Id == item.EquipmentId &&
                            equipment.LaboratoryId == laboratoryId),
                cancellationToken))
            return false;

        cancellationToken.ThrowIfCancellationRequested();
        return await equipmentService.DeleteServiceAsync(serviceId);
    }

    public async Task<IReadOnlyList<AvailabilitySlotResponse>> GetAvailabilityAsync(
        Guid? serviceId,
        Guid? laboratoryId,
        bool availableOnly,
        CancellationToken cancellationToken)
    {
        var query = db.AvailabilitySlots.AsNoTracking().AsQueryable();
        if (serviceId.HasValue)
            query = query.Where(slot => slot.ServiceId == serviceId.Value);
        if (availableOnly)
            query = query.Where(slot => slot.Status == "AVAILABLE");
        if (laboratoryId.HasValue)
        {
            var ownerId = laboratoryId.Value;
            query = query.Where(slot => db.Services.Any(service =>
                service.Id == slot.ServiceId &&
                db.Equipment.Any(equipment =>
                    equipment.Id == service.EquipmentId &&
                    equipment.LaboratoryId == ownerId)));
        }
        else if (availableOnly)
        {
            query = query.Where(slot => db.Services.Any(service =>
                service.Id == slot.ServiceId &&
                service.Status == "ACTIVE" &&
                db.Equipment.Any(equipment =>
                    equipment.Id == service.EquipmentId &&
                    equipment.Status == "ACTIVE" &&
                    !equipment.IsDraft &&
                    db.Laboratories.Any(laboratory =>
                        laboratory.Id == equipment.LaboratoryId &&
                        laboratory.Status == "ACTIVE"))));
        }

        return (await query
                .OrderBy(slot => slot.AvailableOn)
                .ThenBy(slot => slot.StartsAt)
                .ToListAsync(cancellationToken))
            .Select(ToResponse)
            .ToArray();
    }

    public async Task<AvailabilitySlotResponse> CreateAvailabilityAsync(
        Guid laboratoryId,
        CreateAvailabilitySlotRequest request,
        CancellationToken cancellationToken)
    {
        if (!await OwnsServiceAsync(laboratoryId, request.ServiceId, cancellationToken))
            throw new KeyNotFoundException("Service not found for this laboratory.");

        var slot = new AvailabilitySlot
        {
            ServiceId = request.ServiceId,
            AvailableOn = request.AvailableOn,
            StartsAt = request.StartsAt,
            EndsAt = request.EndsAt,
            Status = "AVAILABLE"
        };
        cancellationToken.ThrowIfCancellationRequested();
        var id = await equipmentService.CreateSlotAsync(slot);
        var created = await db.AvailabilitySlots.AsNoTracking()
            .SingleAsync(item => item.Id == id, cancellationToken);
        return ToResponse(created);
    }

    public async Task<AvailabilitySlotResponse?> UpdateAvailabilityAsync(
        Guid laboratoryId,
        Guid slotId,
        UpdateAvailabilitySlotRequest request,
        CancellationToken cancellationToken)
    {
        var slot = await GetOwnedSlotAsync(laboratoryId, slotId, cancellationToken);
        if (slot is null)
            return null;

        slot.AvailableOn = request.AvailableOn;
        slot.StartsAt = request.StartsAt;
        slot.EndsAt = request.EndsAt;
        slot.Status = request.Status.ToUpperInvariant();
        cancellationToken.ThrowIfCancellationRequested();
        if (!await equipmentService.UpdateSlotAsync(slot))
            return null;

        var updated = await db.AvailabilitySlots.AsNoTracking()
            .SingleAsync(item => item.Id == slotId, cancellationToken);
        return ToResponse(updated);
    }

    public async Task<bool> DeleteAvailabilityAsync(
        Guid laboratoryId,
        Guid slotId,
        CancellationToken cancellationToken)
    {
        if (await GetOwnedSlotAsync(laboratoryId, slotId, cancellationToken) is null)
            return false;

        cancellationToken.ThrowIfCancellationRequested();
        return await equipmentService.DeleteSlotAsync(slotId);
    }

    private Task<bool> OwnsServiceAsync(
        Guid laboratoryId,
        Guid serviceId,
        CancellationToken cancellationToken)
        => db.Services.AnyAsync(
            service => service.Id == serviceId &&
                       db.Equipment.Any(equipment =>
                           equipment.Id == service.EquipmentId &&
                           equipment.LaboratoryId == laboratoryId),
            cancellationToken);

    private async Task<AvailabilitySlot?> GetOwnedSlotAsync(
        Guid laboratoryId,
        Guid slotId,
        CancellationToken cancellationToken)
        => await (
            from slot in db.AvailabilitySlots.AsNoTracking()
            join service in db.Services.AsNoTracking()
                on slot.ServiceId equals service.Id
            join equipment in db.Equipment.AsNoTracking()
                on service.EquipmentId equals equipment.Id
            where slot.Id == slotId && equipment.LaboratoryId == laboratoryId
            select slot)
            .SingleOrDefaultAsync(cancellationToken);

    private static LaboratoryResponse ToResponse(Laboratory laboratory)
        => new(
            laboratory.Id,
            laboratory.Name,
            laboratory.Type,
            laboratory.Status,
            laboratory.Description,
            laboratory.StreetAddress,
            laboratory.City,
            laboratory.State,
            laboratory.Country,
            laboratory.PostalCode,
            laboratory.PhoneCountryCode,
            laboratory.PhoneNumber,
            laboratory.LicenceNumber,
            laboratory.IssuingAuthority,
            laboratory.LicenceIssuedOn,
            laboratory.LicenceExpiresOn,
            laboratory.WorkingDays,
            laboratory.OpeningTime,
            laboratory.ClosingTime,
            ApiDateTime.ToOffset(laboratory.CreatedAt),
            ApiDateTime.ToOffset(laboratory.UpdatedAt));

    private static EquipmentResponse ToResponse(Equipment equipment)
        => new(
            equipment.Id,
            equipment.LaboratoryId,
            equipment.Name,
            equipment.Model,
            equipment.Description,
            equipment.Status,
            equipment.IsDraft,
            equipment.DraftStep,
            equipment.ImageStorageKey,
            ApiDateTime.ToOffset(equipment.PublishedAt),
            ApiDateTime.ToOffset(equipment.CreatedAt),
            ApiDateTime.ToOffset(equipment.UpdatedAt));

    private static ServiceResponse ToResponse(PharmaFlow.Api.Models.Service service)
        => new(
            service.Id,
            service.EquipmentId,
            service.Name,
            service.Description,
            service.Price,
            service.Currency,
            service.MinimumSampleQuantity,
            service.SampleUnit,
            service.SampleType,
            service.EstimatedDuration,
            service.Status,
            ApiDateTime.ToOffset(service.CreatedAt),
            ApiDateTime.ToOffset(service.UpdatedAt));

    private static AvailabilitySlotResponse ToResponse(AvailabilitySlot slot)
        => new(
            slot.Id,
            slot.ServiceId,
            slot.AvailableOn,
            slot.StartsAt,
            slot.EndsAt,
            slot.Status,
            ApiDateTime.ToOffset(slot.CreatedAt),
            ApiDateTime.ToOffset(slot.UpdatedAt));
}
