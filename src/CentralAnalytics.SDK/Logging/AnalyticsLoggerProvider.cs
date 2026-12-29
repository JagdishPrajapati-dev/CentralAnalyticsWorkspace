using CentralAnalytics.SDK.Abstractions;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace CentralAnalytics.SDK.Logging;

    [ProviderAlias("CentralAnalytics")]
    public class AnalyticsLoggerProvider:ILoggerProvider
    {
        private readonly ConcurrentDictionary<string, AnalyticsLogger> _loggers = new();
        private readonly Func<string, LogLevel, bool> _filter;
        private readonly IAnalyticsLogSink _sink;

        public AnalyticsLoggerProvider(IAnalyticsLogSink sink,Func<string, LogLevel, bool>? filter = null)
        {
        _sink = sink;
        _filter = filter ?? ((category, level) => 
        level >= LogLevel.Information && 
        !category.StartsWith("CentralAnalytics.SDK", StringComparison.Ordinal) && 
        !category.StartsWith("Microsoft.EntityFrameworkCore",StringComparison.Ordinal));
        }
    public ILogger CreateLogger(string categoryName) => _loggers.GetOrAdd(categoryName, name => new AnalyticsLogger(name, _sink, _filter));
    public void Dispose() => _loggers.Clear();
    }

