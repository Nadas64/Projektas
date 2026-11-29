using backend.Models;

namespace backend.Data.Repositories.Interfaces;

public interface IPriceAlertRepository : IRepository<PriceAlert>
{
    Task<List<PriceAlert>> GetByUserAsync(int userId, CancellationToken cancellationToken = default);

    Task<List<PriceAlert>> GetByUserAndSymbolAsync(
        int userId,
        string symbol,
        CancellationToken cancellationToken = default);

    Task<List<PriceAlert>> GetActiveAsync(CancellationToken cancellationToken = default);
}
