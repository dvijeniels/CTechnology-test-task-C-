namespace PaymentApi.Services
{
    public class BruteForceProtectionService : IBruteForceProtectionService
    {
        private readonly Dictionary<string, (int attempts, DateTime lastAttempt)> _attempts = new();
        private readonly TimeSpan _blockTime = TimeSpan.FromMinutes(15);
        private const int MaxAttempts = 5;

        public void RecordFailedAttempt(string ipAddress)
        {
            lock (_attempts)
            {
                if (!_attempts.TryGetValue(ipAddress, out var attemptInfo))
                {
                    attemptInfo = (0, DateTime.UtcNow);
                }

                attemptInfo.attempts++;
                attemptInfo.lastAttempt = DateTime.UtcNow;
                _attempts[ipAddress] = attemptInfo;
            }
        }

        public bool IsBlocked(string ipAddress)
        {
            lock (_attempts)
            {
                if (!_attempts.TryGetValue(ipAddress, out var attemptInfo))
                    return false;

                if (DateTime.UtcNow - attemptInfo.lastAttempt > _blockTime)
                {
                    _attempts.Remove(ipAddress);
                    return false;
                }

                return attemptInfo.attempts >= MaxAttempts;
            }
        }

        public void ResetAttempts(string ipAddress)
        {
            lock (_attempts)
            {
                _attempts.Remove(ipAddress);
            }
        }
    }
}