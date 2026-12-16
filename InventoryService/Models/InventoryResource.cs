namespace InventoryService.Models;

public class InventoryResource
{
    public string ResourceId { get; set; } = string.Empty;

    public int InitialCapacity { get; set; }

    public int AvailableCapacity { get; set; }
}