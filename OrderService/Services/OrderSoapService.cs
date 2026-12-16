using System.ServiceModel;
using System.Xml.Serialization;
using InventoryService;
using Grpc.Core;

namespace OrderService.Services;

[ServiceContract]
public interface IOrderSoapService
{
    [OperationContract]
    Task<AvailabilityResult> GetAvailability(string resourceId);
}

[XmlType]
public class AvailabilityResult
{
    public string ResourceId { get; set; } = string.Empty;

    public int AvailableCapacity { get; set; }

    public string Message { get; set; } = string.Empty;
}

public class OrderSoapService : IOrderSoapService
{
    private readonly Inventory.InventoryClient _inventoryClient;

    public OrderSoapService(Inventory.InventoryClient inventoryClient)
    {
        _inventoryClient = inventoryClient;
    }

    public async Task<AvailabilityResult> GetAvailability(string resourceId)
    {
        if (string.IsNullOrWhiteSpace(resourceId))
        {
            throw new FaultException("Resource ID is required.");
        }

        try
        {
            var response = await _inventoryClient.GetAvailabilityAsync(
                new AvailabilityRequest
                {
                    ResourceId = resourceId
                });

            if (!response.Success)
            {
                throw new FaultException("Invalid Resource ID: " + resourceId);
            }

            return new AvailabilityResult
            {
                ResourceId = response.ResourceId,
                AvailableCapacity = response.AvailableCapacity,
                Message = "Availability retrieved successfully."
            };
        }
        catch (RpcException)
        {
            throw new FaultException("Inventory Service is unavailable.");
        }
    }
}