using CentralAnalytics.SDK.Abstractions;
using CentralAnalytics.SDK.Data;
using CentralAnalytics.SDK.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CentralAnalytics.SDK.Internal
{
    internal sealed class AnalyticsQueryService : IAnalyticsQueryService
    {
        private readonly AnalyticsDbContext _db;

        public AnalyticsQueryService(AnalyticsDbContext db)
        {
            _db = db;
        }

        public async Task<PagedResult<OperationLogEntity>> GetOperationLogsAsync(
            LogQueryFilter filter,CancellationToken cancellationToken = default)
        {
            var page = Math.Max(1, filter.Page);
            var pageSize = Math.Clamp(filter.PageSize, 1, 200);

            var query = _db.OperationLogs.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.ApplicationName))
                query = query.Where(x => x.ApplicationName == filter.ApplicationName);

            if (!string.IsNullOrWhiteSpace(filter.Level))
                query = query.Where(x => x.Level == filter.Level);

            if (!string.IsNullOrWhiteSpace(filter.CorrelationId))
                query = query.Where(x => x.CorrelationId == filter.CorrelationId);

            if (!string.IsNullOrWhiteSpace(filter.Search))
                query = query.Where(x => x.Message.Contains(filter.Search) || x.Category.Contains(filter.Search)); 
            
            if (filter.FromDate.HasValue)
                query = query.Where(x => x.TimestampUtc <= filter.FromDate.Value);

            if (filter.ToDate.HasValue)
                query = query.Where(x => x.TimestampUtc <= filter.ToDate.Value);


            var total = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(x => x.TimestampUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<OperationLogEntity>(items, total, page, pageSize);
        }

        public async Task<PagedResult<CrudAuditLogEntity>> GetCrudAuditLogsAsync(
            CrudAuditQueryFilter filter,
            CancellationToken cancellationToken = default)
        {
            var page = Math.Max(1, filter.Page);
            var pageSize = Math.Clamp(filter.PageSize, 1, 200);

            var query = _db.CrudAuditLogs.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.ApplicationName))
                query = query.Where(x => x.ApplicationName == filter.ApplicationName);

            if (!string.IsNullOrWhiteSpace(filter.EntityName))
                query = query.Where(x => x.EntityName == filter.EntityName);

            if (!string.IsNullOrWhiteSpace(filter.Operation))
                query = query.Where(x => x.Operation == filter.Operation);

            if (!string.IsNullOrWhiteSpace(filter.RecordId))
                query = query.Where(x => x.RecordId == filter.RecordId);

            if (!string.IsNullOrWhiteSpace(filter.ActorId))
                query = query.Where(x => x.ActorId == filter.ActorId);

            if (!string.IsNullOrWhiteSpace(filter.CorrelationId))
                query = query.Where(x => x.CorrelationId == filter.CorrelationId);

            if (filter.FromDate.HasValue)
                query = query.Where(x => x.TimestampUtc >= filter.FromDate.Value);

            if (filter.ToDate.HasValue)
                query = query.Where(x => x.TimestampUtc <= filter.ToDate.Value);

            var total = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(x => x.TimestampUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<CrudAuditLogEntity>(items, total, page, pageSize);
        }
    }
}
