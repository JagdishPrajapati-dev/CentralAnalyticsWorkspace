namespace CentralAnalytics.SDK.Data.Entities;

    public sealed class OperationLogEntity
    {
        public Guid Id { get; set; }
        public string ApplicationName { get; set; } = string.Empty;
        public string Environment { get; set; } = string.Empty;
        public string Level { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? Exception { get; set; }
        public string? CorrelationId { get; set; }
        public string? RequestPath { get; set; }
        public int? StatusCode { get; set; }
        public string? UserId { get; set; }
        public string Source { get; set; } = "Manual";
        public string? MetadataJson { get; set; }
        public DateTime TimestampUtc { get; set; }
    }
