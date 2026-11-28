using backend.Data.Repositories.Interfaces;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Data.Repositories.Implementations;

public class PriceAlertRepository(AppDbContext db) : Repository<PriceAlert>(db), IPriceAlertRepository
{
    public Task<List<PriceAlert>> GetByUserAsync(int userId, CancellationToken cancellationToken = default)
        => Db.PriceAlerts
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<List<PriceAlert>> GetByUserAndSymbolAsync(
        int userId,
        string symbol,
        CancellationToken cancellationToken = default)
        => Db.PriceAlerts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.Symbol == symbol)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<List<PriceAlert>> GetActiveAsync(CancellationToken cancellationToken = default)
        => Db.PriceAlerts
            .AsNoTracking()
            .Where(a => a.IsActive)
            .ToListAsync(cancellationToken);
}
