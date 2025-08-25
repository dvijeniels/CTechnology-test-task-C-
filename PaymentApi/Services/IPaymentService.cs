namespace PaymentApi.Services
{
    public interface IPaymentService
    {
        Task<(bool success, string message)> ProcessPaymentAsync(Guid userId);
        Task<decimal> GetUserBalanceAsync(Guid userId);
    }
}