namespace OrderProcessor.Core.Interfaces
{
    public interface IEmailService
    {
        void SendOrderConfirmation(string customerEmail, int orderId);
    }
}