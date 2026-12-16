using System.ServiceModel;

namespace OrderService.Services;

[ServiceContract]
public interface IOrderSoapService
{
    [OperationContract]
    string GetServiceStatus();
}

public class OrderSoapService : IOrderSoapService
{
    public string GetServiceStatus()
    {
        return "Order SOAP Service is running successfully.";
    }
}