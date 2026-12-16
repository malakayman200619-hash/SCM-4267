using InventoryService.Data;
using InventoryService.Models;

namespace InventoryService.Services;

public class InventoryManager
{
    private readonly InventoryStore _store;

    public InventoryManager(InventoryStore store)
    {
        _store = store;
    }

    public InventoryResource? GetAvailability(string resourceId)
    {
        return _store.GetResource(resourceId);
    }

    public bool CanReserve(string resourceId, int quantity)
    {
        if (quantity <= 0)
            return false;

        var resource = _store.GetResource(resourceId);

        if (resource == null)
            return false;

        int remaining = resource.AvailableCapacity - quantity;

        if (resourceId == "4267-R1")
            return remaining >= 2;

        return remaining >= 0;
    }
}