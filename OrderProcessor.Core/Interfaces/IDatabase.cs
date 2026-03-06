using OrderProcessor.Core.Models;

namespace OrderProcessor.Core.Interfaces
{
    public interface IDatabase
    {
        bool IsConnected { get; }
        void Connect();
        void Save(Order order);
        Order GetOrder(int id);
    }
}