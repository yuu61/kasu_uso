using kasu_uso.Application;
using kasu_uso.Domain;
using kasu_uso.Infrastructure.Llm;
using Prometheus;

namespace kasu_uso.Infrastructure.Monitoring;

/// <summary>
/// Prometheus によるメトリクス実装。
/// メトリクス名とラベルはダッシュボード等から参照される外部との契約なので、既存のものは変えない。
/// </summary>
internal sealed class PrometheusMetrics : IUsageMetrics, IMetricsCatalog, ILlmApiMetrics
{
    // セッション関連メトリクス
    private readonly Gauge _activeSessionsGauge = Metrics
        .CreateGauge("kasu_uso_active_sessions_total", "現在のアクティブセッション数");

    private readonly Counter _totalSessionsCounter = Metrics
        .CreateCounter("kasu_uso_sessions_total", "総セッション数");

    // 生成 AI の API 関連メトリクス（プロバイダーごとに同じ形の 3 点セットを持つ）
    private readonly ApiMetrics _openAiApi = ApiMetrics.Create(
        "openai",
        "OpenAI API",
        Histogram.LinearBuckets(0.1, 0.1, 20)); // 0.1秒から2秒まで0.1秒刻み

    private readonly ApiMetrics _anthropicApi = ApiMetrics.Create(
        "anthropic",
        "Claude API",
        [0.25, 0.5, 1, 2, 3, 5, 8, 13, 20, 30, 60]); // 思考を伴うため OpenAI より広めに取る

    // ユーザー操作関連メトリクス
    private readonly Counter _messagesSentCounter = Metrics
        .CreateCounter("kasu_uso_messages_sent_total", "送信されたメッセージ数");

    private readonly Counter _generateButtonClicksCounter = Metrics
        .CreateCounter("kasu_uso_generate_button_clicks_total", "生成ボタンクリック回数");

    // アプリケーションパフォーマンス関連メトリクス
    private readonly Histogram _pageLoadTime = Metrics
        .CreateHistogram("kasu_uso_page_load_duration_seconds", "ページ読み込み時間");

    private readonly Counter _errorCounter = Metrics
        .CreateCounter("kasu_uso_errors_total", "アプリケーションエラー回数", new[] { "error_type" });

    // ビジネスメトリクス
    private readonly Counter _monthSelectionCounter = Metrics
        .CreateCounter("kasu_uso_month_selections_total", "月選択回数", new[] { "month" });

    private readonly Counter _shareButtonClicksCounter = Metrics
        .CreateCounter("kasu_uso_share_button_clicks_total", "シェアボタンクリック回数", new[] { "platform" });

    // セッション管理
    private readonly HashSet<string> _activeSessions = new();
    private readonly object _sessionLock = new();

    public void SessionStarted(string sessionId)
    {
        lock (_sessionLock)
        {
            if (_activeSessions.Add(sessionId))
            {
                _activeSessionsGauge.Set(_activeSessions.Count);
                _totalSessionsCounter.Inc();
            }
        }
    }

    public void SessionEnded(string sessionId)
    {
        lock (_sessionLock)
        {
            if (_activeSessions.Remove(sessionId))
            {
                _activeSessionsGauge.Set(_activeSessions.Count);
            }
        }
    }

    public void PageLoaded(TimeSpan duration) => _pageLoadTime.Observe(duration.TotalSeconds);

    public void SeasonMonthSelected(SeasonMonth seasonMonth) =>
        _monthSelectionCounter.WithLabels(seasonMonth.Value).Inc();

    public void ShareButtonClicked(string platform) =>
        _shareButtonClicksCounter.WithLabels(platform).Inc();

    public void GenerationRequested()
    {
        _generateButtonClicksCounter.Inc();
        _messagesSentCounter.Inc();
    }

    public void ErrorOccurred(string errorType) => _errorCounter.WithLabels(errorType).Inc();

    public void RecordCall(LlmProvider provider, string model, bool succeeded, TimeSpan duration)
    {
        var api = ApiMetricsFor(provider);
        api.Calls.WithLabels(succeeded ? "success" : "error", model).Inc();
        api.Duration.Observe(duration.TotalSeconds);
    }

    public void RecordError(LlmProvider provider, string errorType) =>
        ApiMetricsFor(provider).Errors.WithLabels(errorType).Inc();

    public IReadOnlyDictionary<string, string> GetMetricsInfo() => new Dictionary<string, string>
    {
        ["セッション"] = "kasu_uso_active_sessions_total, kasu_uso_sessions_total",
        ["OpenAI API"] = _openAiApi.Names,
        ["Claude API"] = _anthropicApi.Names,
        ["ユーザー操作"] = "kasu_uso_messages_sent_total, kasu_uso_generate_button_clicks_total",
        ["パフォーマンス"] = "kasu_uso_page_load_duration_seconds, kasu_uso_errors_total",
        ["ビジネス"] = "kasu_uso_month_selections_total, kasu_uso_share_button_clicks_total",
    };

    private ApiMetrics ApiMetricsFor(LlmProvider provider) => provider switch
    {
        LlmProvider.Anthropic => _anthropicApi,
        _ => _openAiApi,
    };

    private sealed record ApiMetrics(Counter Calls, Histogram Duration, Counter Errors, string Names)
    {
        private static readonly string[] CallLabelNames = ["status", "model"];
        private static readonly string[] ErrorLabelNames = ["error_type"];

        public static ApiMetrics Create(string prefix, string displayName, double[] durationBuckets)
        {
            var callsName = $"kasu_uso_{prefix}_api_calls_total";
            var durationName = $"kasu_uso_{prefix}_api_duration_seconds";
            var errorsName = $"kasu_uso_{prefix}_api_errors_total";

            return new ApiMetrics(
                Metrics.CreateCounter(callsName, $"{displayName}呼び出し回数", CallLabelNames),
                Metrics.CreateHistogram(
                    durationName,
                    $"{displayName}応答時間",
                    new HistogramConfiguration { Buckets = durationBuckets }),
                Metrics.CreateCounter(errorsName, $"{displayName}エラー回数", ErrorLabelNames),
                $"{callsName}, {durationName}, {errorsName}");
        }
    }
}
