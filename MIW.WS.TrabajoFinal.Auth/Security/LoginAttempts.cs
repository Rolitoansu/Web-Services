using System.Collections.Concurrent;

namespace MIW.WS.TrabajoFinal.Auth.Security
{
    public class LoginAttempts
    {
        private const int MaxFailures = 5;
        private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);

        private readonly ConcurrentDictionary<string, (int Failures, DateTime Since)> _failures =
            new(StringComparer.OrdinalIgnoreCase);

        public bool IsBlocked(string email) =>
            _failures.TryGetValue(email, out var f) && f.Failures >= MaxFailures && DateTime.UtcNow - f.Since < Window;

        public void Fail(string email) => _failures.AddOrUpdate(email,
            _ => (1, DateTime.UtcNow),
            (_, f) => DateTime.UtcNow - f.Since < Window ? (f.Failures + 1, f.Since) : (1, DateTime.UtcNow));

        public void Reset(string email) => _failures.TryRemove(email, out _);
    }
}
