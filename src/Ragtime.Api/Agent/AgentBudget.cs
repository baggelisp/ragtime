using Microsoft.Extensions.Options;
using Ragtime.Api.Http;

namespace Ragtime.Api.Agent;

/// <summary>
/// What agent mode may use: turns per client address, by hour and by day, and model calls per day for all clients
/// together. It is apart from the question limits, so that running out leaves answer mode working. The times of the
/// turns are kept, rather than counted by a rate limiter, so that a refusal can say truthfully when to come back.
/// </summary>
internal sealed class AgentBudget(IOptions<RateLimitOptions> options, TimeProvider timeProvider)
{
    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);
    private static readonly TimeSpan Day = TimeSpan.FromDays(1);

    private readonly Lock _lock = new();
    private readonly Dictionary<string, List<DateTimeOffset>> _turns = [];
    private DateTimeOffset _callsSince;
    private DateTimeOffset _sweptAt;
    private int _calls;

    /// <summary>How long until this client may start a turn. Null when it may start one now.</summary>
    public TimeSpan? FindWaitOrNull(HttpContext context)
    {
        lock (_lock) return FindWait(DecideKey(context), timeProvider.GetUtcNow());
    }

    /// <summary>Counts a turn, unless this client has to wait.</summary>
    public TimeSpan? StartTurnOrNull(HttpContext context)
    {
        var client = DecideKey(context);
        lock (_lock)
        {
            var now = timeProvider.GetUtcNow();
            if (FindWait(client, now) is { } wait) return wait;

            Sweep(now);
            if (!_turns.TryGetValue(client, out var turns)) _turns[client] = turns = [];
            turns.Add(now);

            return null;
        }
    }

    public bool TryTakeModelCall()
    {
        lock (_lock)
        {
            var now = timeProvider.GetUtcNow();
            if (now - _callsSince >= Day)
            {
                _callsSince = now;
                _calls = 0;
            }

            if (_calls >= options.Value.AgentModelCallsPerDayTotal) return false;

            _calls++;

            return true;
        }
    }

    private static string DecideKey(HttpContext context) =>
        RateLimitExtensions.DecideClientKey(context.Connection.RemoteIpAddress);

    /// <summary>The longest wait of the limits that are reached.</summary>
    private TimeSpan? FindWait(string client, DateTimeOffset now)
    {
        var wait = TimeSpan.Zero;
        if (_turns.TryGetValue(client, out var turns))
        {
            turns.RemoveAll(turn => now - turn >= Day);
            wait = Longer(wait, FindWaitForTurns(turns, options.Value.AgentTurnsPerHour, Hour, now));
            wait = Longer(wait, FindWaitForTurns(turns, options.Value.AgentTurnsPerDay, Day, now));
        }

        if (_calls >= options.Value.AgentModelCallsPerDayTotal) wait = Longer(wait, _callsSince + Day - now);

        return wait > TimeSpan.Zero ? wait : null;
    }

    /// <summary>The turns are in order, so the oldest one that still counts against the limit decides.</summary>
    private static TimeSpan FindWaitForTurns(
        List<DateTimeOffset> turns,
        int limit,
        TimeSpan window,
        DateTimeOffset now) =>
        turns.Count < limit ? TimeSpan.Zero : turns[^limit] + window - now;

    private static TimeSpan Longer(TimeSpan first, TimeSpan second) => first > second ? first : second;

    /// <summary>Forgets clients whose turns no longer count, so that they do not pile up.</summary>
    private void Sweep(DateTimeOffset now)
    {
        if (now - _sweptAt < Hour) return;

        _sweptAt = now;
        foreach (var (client, turns) in _turns)
        {
            if (turns.Count == 0 || now - turns[^1] >= Day) _turns.Remove(client);
        }
    }
}
