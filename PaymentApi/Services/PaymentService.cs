using Microsoft.EntityFrameworkCore;
using PaymentApi.Data;
using PaymentApi.Models;

namespace PaymentApi.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly AppDbContext _context;

        public PaymentService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<(bool success, string message)> ProcessPaymentAsync(Guid userId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var user = await _context.Users
                    .Where(u => u.Id == userId)
                    .FirstOrDefaultAsync();

                if (user == null)
                    return (false, "User not found");

                const decimal paymentAmount = 1.10m;

                if (user.Balance < paymentAmount)
                    return (false, "Insufficient funds");

                user.Balance -= paymentAmount;

                var payment = new Payment
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Amount = paymentAmount,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return (true, $"Payment of {paymentAmount:C} processed successfully. New balance: {user.Balance:C}");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, $"Payment failed: {ex.Message}");
            }
        }

        public async Task<decimal> GetUserBalanceAsync(Guid userId)
        {
            var user = await _context.Users.FindAsync(userId);
            return user?.Balance ?? 0;
        }
    }
}