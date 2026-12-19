using System.Collections.Concurrent;
using VibeDeck.Api.Models;

namespace VibeDeck.Api.Services;

public interface IRerollQuotaService
{
    QuotaStatusResponse GetStatus(string clientId);
    (bool Allowed, QuotaStatusResponse Status) TryConsumeReroll(string clientId);
    QuotaStatusResponse UpgradeToPro(string clientId);
    QuotaStatusResponse ResetQuota(string clientId);
}

/// <summary>
/// Tracks free reroll credits (3 per user/client) in memory.
/// Swap with EF Core + SQL Server/PostgreSQL when adding persistent user accounts.
/// </summary>
public sealed class InMemoryRerollQuotaService : IRerollQuotaService
{
    public const int MaxFreeRerolls = 3;

    private sealed class ClientQuotaState
    {
        public int RemainingRerolls { get; set; } = MaxFreeRerolls;
        public bool IsPro { get; set; }
        public object SyncRoot { get; } = new();
    }

    private readonly ConcurrentDictionary<string, ClientQuotaState> _states = new();

    public QuotaStatusResponse GetStatus(string clientId)
    {
        var state = _states.GetOrAdd(clientId, _ => new ClientQuotaState());
        lock (state.SyncRoot)
        {
            return ToDto(state);
        }
    }

    public (bool Allowed, QuotaStatusResponse Status) TryConsumeReroll(string clientId)
    {
        var state = _states.GetOrAdd(clientId, _ => new ClientQuotaState());
        lock (state.SyncRoot)
        {
            if (state.IsPro)
            {
                return (true, ToDto(state));
            }

            if (state.RemainingRerolls <= 0)
            {
                return (false, ToDto(state));
            }

            state.RemainingRerolls--;
            return (true, ToDto(state));
        }
    }

    public QuotaStatusResponse UpgradeToPro(string clientId)
    {
        var state = _states.GetOrAdd(clientId, _ => new ClientQuotaState());
        lock (state.SyncRoot)
        {
            state.IsPro = true;
            return ToDto(state);
        }
    }

    public QuotaStatusResponse ResetQuota(string clientId)
    {
        var state = _states.GetOrAdd(clientId, _ => new ClientQuotaState());
        lock (state.SyncRoot)
        {
            state.IsPro = false;
            state.RemainingRerolls = MaxFreeRerolls;
            return ToDto(state);
        }
    }

    private static QuotaStatusResponse ToDto(ClientQuotaState state) =>
        new(state.RemainingRerolls, MaxFreeRerolls, state.IsPro);
}
