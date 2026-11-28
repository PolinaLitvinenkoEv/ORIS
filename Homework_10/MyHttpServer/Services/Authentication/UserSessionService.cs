using System.Collections.Concurrent;
using MyHttpServer.Framework.Authentication;

namespace MyHttpServer.Services.Authentication;

/// <summary>
/// Реализует управление пользовательскими сеансами
/// с хранением данных в оперативной памяти.
/// </summary>
public sealed class UserSessionService : IUserSessionService
{
    private readonly ConcurrentDictionary<string, SessionInfo> _sessions = new();
    private readonly TimeSpan _sessionLifetime;

    /// <summary>
    /// Создаёт сервис со стандартным временем жизни сеанса (30 минут).
    /// </summary>
    public UserSessionService() : this(TimeSpan.FromMinutes(30))
    {
    }

    /// <summary>
    /// Создаёт сервис с заданным временем жизни сеанса.
    /// Используется в модульных тестах.
    /// </summary>
    internal UserSessionService(TimeSpan sessionLifetime)
    {
        _sessionLifetime = sessionLifetime;
    }

    /// <inheritdoc />
    public string CreateSession(int userId)
    {
        string sessionId = Guid.NewGuid().ToString("N");

        var session = new SessionInfo(
            userId,
            DateTimeOffset.UtcNow.Add(_sessionLifetime));

        if (!_sessions.TryAdd(sessionId, session))
        {
            throw new InvalidOperationException(
                "Не удалось создать уникальный сеанс.");
        }

        return sessionId;
    }

    /// <inheritdoc />
    public int? GetUserId(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return null;

        if (!_sessions.TryGetValue(sessionId, out SessionInfo? session))
            return null;

        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _sessions.TryRemove(sessionId, out _);
            return null;
        }

        return session.UserId;
    }

    /// <inheritdoc />
    public void RemoveSession(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return;

        _sessions.TryRemove(sessionId, out _);
    }

    private sealed record SessionInfo(int UserId, DateTimeOffset ExpiresAt);
}