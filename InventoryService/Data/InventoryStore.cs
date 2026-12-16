using InventoryService.Models;

namespace InventoryService.Data;

public class InventoryStore
{
    private readonly Dictionary<string, InventoryResource> resources = new();

    private readonly Dictionary<string, (string ResourceId, int Quantity)> reservations = new();

    private readonly object lockObject = new();

    public InventoryStore()
    {
        Reset();
    }

    public void Reset()
    {
        lock (lockObject)
        {
            resources.Clear();
            reservations.Clear();

            resources["4267-R1"] = new InventoryResource
            {
                ResourceId = "4267-R1",
                InitialCapacity = 4287,
                AvailableCapacity = 4287
            };

            resources["4267-R2"] = new InventoryResource
            {
                ResourceId = "4267-R2",
                InitialCapacity = 4292,
                AvailableCapacity = 4292
            };

            resources["4267-R3"] = new InventoryResource
            {
                ResourceId = "4267-R3",
                InitialCapacity = 4297,
                AvailableCapacity = 4297
            };
        }
    }

    public InventoryResource? GetResource(string resourceId)
    {
        lock (lockObject)
        {
            return resources.TryGetValue(resourceId, out var resource)
                ? resource
                : null;
        }
    }

    public bool Reserve(string transactionId, string resourceId, int quantity)
    {
        lock (lockObject)
        {
            if (string.IsNullOrWhiteSpace(transactionId) || quantity <= 0)
                return false;

            if (reservations.ContainsKey(transactionId))
                return false;

            if (!resources.TryGetValue(resourceId, out var resource))
                return false;

            int remaining = resource.AvailableCapacity - quantity;

            if (resourceId == "4267-R1" && remaining < 2)
                return false;

            if (remaining < 0)
                return false;

            resource.AvailableCapacity = remaining;
            reservations[transactionId] = (resourceId, quantity);

            return true;
        }
    }

    public bool Adjust(string transactionId, int newQuantity)
    {
        lock (lockObject)
        {
            if (!reservations.TryGetValue(transactionId, out var reservation))
                return false;

            if (newQuantity <= 0)
                return false;

            var resource = resources[reservation.ResourceId];

            int difference = newQuantity - reservation.Quantity;
            int remaining = resource.AvailableCapacity - difference;

            if (reservation.ResourceId == "4267-R1" && remaining < 2)
                return false;

            if (remaining < 0)
                return false;

            resource.AvailableCapacity = remaining;

            reservations[transactionId] = (
                reservation.ResourceId,
                newQuantity
            );

            return true;
        }
    }

    public bool Release(string transactionId)
    {
        lock (lockObject)
        {
            if (!reservations.TryGetValue(transactionId, out var reservation))
                return false;

            resources[reservation.ResourceId].AvailableCapacity += reservation.Quantity;

            reservations.Remove(transactionId);

            return true;
        }
    }
}