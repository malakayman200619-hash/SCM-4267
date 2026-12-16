using Grpc.Core;
using InventoryService.Data;

namespace InventoryService.Services;

public class InventoryGrpcService : Inventory.InventoryBase
{
    private readonly InventoryManager _manager;
    private readonly InventoryStore _store;

    public InventoryGrpcService(
        InventoryManager manager,
        InventoryStore store)
    {
        _manager = manager;
        _store = store;
    }

    public override Task<AvailabilityResponse> GetAvailability(
        AvailabilityRequest request,
        ServerCallContext context)
    {
        var resource = _manager.GetAvailability(request.ResourceId);

        if (resource == null)
        {
            return Task.FromResult(new AvailabilityResponse
            {
                Success = false,
                Message = "Resource not found."
            });
        }

        return Task.FromResult(new AvailabilityResponse
        {
            Success = true,
            ResourceId = resource.ResourceId,
            AvailableCapacity = resource.AvailableCapacity,
            Message = "Availability retrieved successfully."
        });
    }

    public override Task<OperationResponse> Reserve(
        ReserveRequest request,
        ServerCallContext context)
    {
        bool success = _store.Reserve(
            request.TransactionId,
            request.ResourceId,
            request.Quantity);

        return Task.FromResult(new OperationResponse
        {
            Success = success,
            Message = success ? "Reservation successful." : "Reservation failed."
        });
    }

    public override Task<OperationResponse> Adjust(
        AdjustRequest request,
        ServerCallContext context)
    {
        bool success = _store.Adjust(
            request.TransactionId,
            request.NewQuantity);

        return Task.FromResult(new OperationResponse
        {
            Success = success,
            Message = success ? "Adjustment successful." : "Adjustment failed."
        });
    }

    public override Task<OperationResponse> Release(
        ReleaseRequest request,
        ServerCallContext context)
    {
        bool success = _store.Release(request.TransactionId);

        return Task.FromResult(new OperationResponse
        {
            Success = success,
            Message = success ? "Release successful." : "Release failed."
        });
    }

    public override Task<OperationResponse> Reset(
        ResetRequest request,
        ServerCallContext context)
    {
        if (!request.Confirm)
        {
            return Task.FromResult(new OperationResponse
            {
                Success = false,
                Message = "Reset requires confirmation."
            });
        }

        _store.Reset();

        return Task.FromResult(new OperationResponse
        {
            Success = true,
            Message = "Inventory reset successfully."
        });
    }
}