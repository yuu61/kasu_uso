using kasu_uso.Domain;
using kasu_uso.Infrastructure.Monitoring;
using System.Diagnostics;

namespace kasu_uso.Infrastructure.Llm;

/// <summary>
/// 生成 AI の API を呼んで嘘を生成する実装の共通部分。
/// API キーの解決、クライアントの使い回し、全体の制限時間、計測、失敗の分類を受け持ち、
/// 派生クラスは各社 SDK とのやり取りだけに集中する。
/// </summary>
/// <typeparam name="TClient">各社 SDK のクライアント型。スレッドセーフで使い回せること。</typeparam>
internal abstract class LlmKasuUsoGenerator<TClient> : IKasuUsoGenerator
    where TClient : class
{
    private readonly ApiKeyResolver _apiKeys;
    private readonly ILlmApiMetrics _metrics;
    private readonly ILogger _logger;
    private TClient? _client;

    protected LlmKasuUsoGenerator(
        ApiKeyResolver apiKeys,
        ILlmApiMetrics metrics,
        LlmOptions llmOptions,
        ILogger logger)
    {
        _apiKeys = apiKeys;
        _metrics = metrics;
        _logger = logger;
        Timeout = llmOptions.Timeout;
    }

    /// <summary>1 回の生成にかけてよい時間の上限。</summary>
    protected TimeSpan Timeout { get; }

    protected abstract LlmProvider Provider { get; }

    protected abstract string Model { get; }

    /// <summary>API キーを探す設定キー（優先順）。環境変数名もそのまま設定キーとして使える。</summary>
    protected abstract IReadOnlyList<string> ApiKeyConfigurationKeys { get; }

    protected abstract TClient CreateClient(string apiKey);

    /// <summary>
    /// API を呼び、生成された本文を返す。
    /// 判別できた失敗は <see cref="KasuUsoGenerationException"/> として送出する。
    /// </summary>
    protected abstract Task<string?> RequestTextAsync(
        TClient client,
        KasuUsoPrompt prompt,
        CancellationToken cancellationToken);

    public async Task<KasuUso> GenerateAsync(KasuUsoPrompt prompt, CancellationToken cancellationToken = default)
    {
        // キー未設定は API を呼ぶ前の失敗なので、API 呼び出しの計測には含めない。
        var client = GetClient();

        // SDK 内部のリトライも含めた全体の制限時間。
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(Timeout);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var text = await RequestTextAsync(client, prompt, deadline.Token).ConfigureAwait(false);
            if (!KasuUso.TryFromGeneratedText(text, out var kasuUso))
            {
                throw new KasuUsoGenerationException(
                    GenerationFailureReason.EmptyResponse,
                    "生成 AI の応答に本文がありませんでした。");
            }

            _metrics.RecordCall(Provider, Model, succeeded: true, stopwatch.Elapsed);
            return kasuUso;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // 呼び出し元の都合によるキャンセルは失敗として数えない。
            throw;
        }
        catch (Exception ex)
        {
            var failure = Classify(ex);

            _metrics.RecordCall(Provider, Model, succeeded: false, stopwatch.Elapsed);
            _metrics.RecordError(Provider, failure.ErrorCode);
            LlmLog.GenerationFailed(
                _logger,
                IsOperationalFailure(failure) ? LogLevel.Error : LogLevel.Warning,
                ex,
                Provider,
                failure.ErrorCode,
                Model);

            if (ReferenceEquals(failure, ex))
            {
                throw;
            }

            throw failure;
        }
    }

    private KasuUsoGenerationException Classify(Exception exception) => exception switch
    {
        KasuUsoGenerationException known => known,

        // 呼び出し元のキャンセルは手前で除外済みなので、ここに来るのは制限時間切れ。
        OperationCanceledException => new KasuUsoGenerationException(
            GenerationFailureReason.Timeout,
            $"{Timeout.TotalSeconds:0} 秒以内に応答がありませんでした。",
            innerException: exception),

        _ => new KasuUsoGenerationException(
            GenerationFailureReason.Unknown,
            "生成 AI の呼び出し中に予期しないエラーが発生しました。",
            innerException: exception),
    };

    /// <summary>運用側で対処が必要になりうる失敗か（利用者の入力や一時的な打ち切りによるものではないか）。</summary>
    private static bool IsOperationalFailure(KasuUsoGenerationException failure) => failure.Reason
        is GenerationFailureReason.ProviderError
        or GenerationFailureReason.NetworkError
        or GenerationFailureReason.Unknown;

    private TClient GetClient()
    {
        if (_client is { } cached)
        {
            return cached;
        }

        var apiKey = _apiKeys.Resolve(ApiKeyConfigurationKeys)
            ?? throw new KasuUsoGenerationException(
                GenerationFailureReason.MissingApiKey,
                $"{Provider} の API キーが設定されていません（{string.Join(" / ", ApiKeyConfigurationKeys)}）。");

        // 同時に初回アクセスが来ても、全員が同じクライアントを使うようにする。
        var created = CreateClient(apiKey);
        return Interlocked.CompareExchange(ref _client, created, null) ?? created;
    }
}

/// <summary>生成 AI の呼び出しに関するログ。</summary>
internal static partial class LlmLog
{
    // 失敗の種類によって Error / Warning を呼び出し側で選ぶため、レベルは引数で受け取る。
    [LoggerMessage(EventId = 200, Message = "{Provider} での生成に失敗しました（{ErrorCode}, model={Model}）")]
    public static partial void GenerationFailed(
        ILogger logger,
        LogLevel level,
        Exception exception,
        LlmProvider provider,
        string errorCode,
        string model);
}
