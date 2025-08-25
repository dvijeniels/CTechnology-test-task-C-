namespace PaymentApi.Services
{
    public interface IBruteForceProtectionService
    {
        void RecordFailedAttempt(string ipAddress);
        bool IsBlocked(string ipAddress);
        void ResetAttempts(string ipAddress);
    }
}