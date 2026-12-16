using Grpc.Net.Client;
using InventoryService;

AppContext.SetSwitch(
    "System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport",
    true
);

using var channel = GrpcChannel.ForAddress("http://localhost:5255");

var client = new Inventory.InventoryClient(channel);

// Adjust reservation from 10 to 15
var adjustResponse = await client.AdjustAsync(
    new AdjustRequest
    {
        TransactionId = "ORDER-1",
        ResourceId = "4267-R1",
        NewQuantity = 15
    }
);

Console.WriteLine("Adjust Success: " + adjustResponse.Success);
Console.WriteLine("Message: " + adjustResponse.Message);

// Check availability
var availability = await client.GetAvailabilityAsync(
    new AvailabilityRequest
    {
        ResourceId = "4267-R1"
    }
);

Console.WriteLine("Capacity after adjustment: " + availability.AvailableCapacity);

// Release reservation
var releaseResponse = await client.ReleaseAsync(
    new ReleaseRequest
    {
        TransactionId = "ORDER-1"
    }
);

Console.WriteLine("Release Success: " + releaseResponse.Success);
Console.WriteLine("Message: " + releaseResponse.Message);

// Check availability again
availability = await client.GetAvailabilityAsync(
    new AvailabilityRequest
    {
        ResourceId = "4267-R1"
    }
);

Console.WriteLine("Capacity after release: " + availability.AvailableCapacity);