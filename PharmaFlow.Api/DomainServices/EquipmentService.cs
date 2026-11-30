using PharmaFlow.Api.Models;
using PharmaFlow.Api.Repositories;

namespace PharmaFlow.Api.DomainServices;

public class EquipmentService
{
    private readonly EquipmentRepository _equipmentRepository;
    private readonly ServiceRepository _serviceRepository;
    private readonly AvailabilitySlotRepository _slotRepository;

    public EquipmentService(EquipmentRepository equipmentRepository, ServiceRepository serviceRepository, AvailabilitySlotRepository slotRepository)
    {
        _equipmentRepository = equipmentRepository;
        _serviceRepository = serviceRepository;
        _slotRepository = slotRepository;
    }

    public Task<Guid> CreateEquipmentAsync(Equipment equipment)
    {
        if (string.IsNullOrWhiteSpace(equipment.Name)) throw new ArgumentException("Equipment name is required.");
        if (string.IsNullOrWhiteSpace(equipment.Description) || equipment.Description.Trim().Length < 10) throw new ArgumentException("Equipment description must contain at least 10 characters.");
        return _equipmentRepository.CreateAsync(equipment);
    }

    public Task<List<Equipment>> GetEquipmentAsync() => _equipmentRepository.GetAllAsync();
    public Task<bool> UpdateEquipmentAsync(Equipment equipment) => _equipmentRepository.UpdateAsync(equipment);
    public Task<bool> DeleteEquipmentAsync(Guid id) => _equipmentRepository.DeleteAsync(id);

    public Task<Guid> CreateServiceAsync(Service service)
    {
        if (string.IsNullOrWhiteSpace(service.Name)) throw new ArgumentException("Service name is required.");
        if (service.MinimumSampleQuantity <= 0) throw new ArgumentException("Minimum sample quantity must be positive.");
        if (service.Price < 0) throw new ArgumentException("Price cannot be negative.");
        return _serviceRepository.CreateAsync(service);
    }

    public Task<List<Service>> GetServicesAsync() => _serviceRepository.GetAllAsync();
    public Task<bool> UpdateServiceAsync(Service service) => _serviceRepository.UpdateAsync(service);
    public Task<bool> DeleteServiceAsync(Guid id) => _serviceRepository.DeleteAsync(id);

    public Task<Guid> CreateSlotAsync(AvailabilitySlot slot)
    {
        if (slot.EndsAt <= slot.StartsAt) throw new ArgumentException("Slot end time must be later than start time.");
        return _slotRepository.CreateAsync(slot);
    }

    public Task<List<AvailabilitySlot>> GetSlotsAsync() => _slotRepository.GetAllAsync();
    public Task<bool> UpdateSlotAsync(AvailabilitySlot slot) => _slotRepository.UpdateAsync(slot);
    public Task<bool> DeleteSlotAsync(Guid id) => _slotRepository.DeleteAsync(id);
}
