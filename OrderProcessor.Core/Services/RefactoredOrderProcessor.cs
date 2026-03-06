using System;
using OrderProcessor.Core.Interfaces;
using OrderProcessor.Core.Models;

namespace OrderProcessor.Core.Services
{
    public class RefactoredOrderProcessor
    {
        private readonly IDatabase _database;
        private readonly IEmailService _emailService;
        private const decimal EmailThreshold = 100m; // Сохраняем магическое число как константу

        public RefactoredOrderProcessor(IDatabase database, IEmailService emailService)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
        }

        public bool ProcessOrder(Order order)
        {
            if (order == null) throw new ArgumentNullException(nameof(order));

            if (order.TotalAmount <= 0) return false;

            try
            {
                if (!_database.IsConnected)
                {
                    _database.Connect();
                }

                _database.Save(order);

                if (order.TotalAmount > EmailThreshold)
                {
                    _emailService.SendOrderConfirmation(order.CustomerEmail, order.Id);
                    order.IsProcessed = true;
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}