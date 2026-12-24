using System;
using System.Collections.Generic;
using System.Text;

namespace CentralAnalytics.SDK.Data.Entities
{
    public sealed class CrudAuditLogEntity
    {
        public Guid Id { get; set; }
        public string ApplicationName { get; set; } = string.Empty;
        public string EntityName { get; set; } = string.Empty;
        public string Operation { get; set; } = string.Empty;
        public string? RecordId { get; set; }
        public string? ActorId { get; set; }
        public string? CorrelationId { get; set; }
        public string? ChangesJson { get; set; }
        public DateTime TimestampUtc { get; set; }
    }
}
