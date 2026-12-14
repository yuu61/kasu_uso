using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;
using kasu_uso.Domain;
using kasu_uso.Infrastructure.Monitoring;
using Microsoft.Extensions.Options;

namespace kasu_uso.Infrastructure.Llm;

/// <summary>
/// Claude の Messages API（<c>POST /v1/messages</c>）で嘘を生成する。
/// </summary>
internal sealed class ClaudeKasuUsoGenerator : LlmKasuUsoGenerator<AnthropicClient>
{
    private const string ServerSideFallbackBeta = "server-side-fallback-2026-07-01";

    private static readonly string[] KeyNames = ["ANTHROPIC_API_KEY", "Anthropic:ApiKey"];

    /// <summary>
    /// 拒否時のサーバー側フォールバック（<c>fallbacks: "default"</c>）に対応するモデル。
    /// 非対応のモデル（Claude Haiku 5.5 など）には送らない。
    /// </summary>
    private static readonly HashSet<string> ModelsWithServerSideFallback = new(StringComparer.OrdinalIgnoreCase)
    {
        "claude-fable-5-2",
        "claude-fable-5-1",
        "claude-opus-5-5",
        "claude-opus-5",
        "claude-sonnet-5-5",
    };

    private readonly AnthropicOptions _options;
    private readonly Effort? _effort;

    public ClaudeKasuUsoGenerator(
        ApiKeyResolver apiKeys,
        ILlmApiMetrics metrics,
        IOptions<LlmOptions> llmOptions,
        IOptions<AnthropicOptions> options,
        ILogger<ClaudeKasuUsoGenerator> logger)
        : base(apiKeys, metrics, llmOptions.Value, logger)
    {
        _options = options.Value;
        if (!TryParseEffort(_options.Effort, out _effort))
        {
            throw new InvalidOperationException($"Anthropic:Effort の値が不正です: {_options.Effort}");
        }
    }

    protected override LlmProvider Provider => LlmProvider.Anthropic;

    protected override string Model => _options.Model;

    protected override IReadOnlyList<string> ApiKeyConfigurationKeys => KeyNames;

    /// <summary>
    /// 設定値を effort に変換する。空は「指定なし（パラメーターを送らない）」として成功扱い。
    /// </summary>
    public static bool TryParseEffort(string? value, out Effort? effort)
    {
        effort = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        if (Enum.TryParse<Effort>(value.Trim(), ignoreCase: true, out var parsed) && Enum.IsDefined(parsed))
        {
            effort = parsed;
            return true;
        }

        return false;
    }

    // キーは明示的に渡す。SDK による環境やプロファイルからの自動解決には頼らない。
    // SDK 側のタイムアウトは 1 回の試行に対するもので、リトライを含む全体は基底クラスが打ち切る。
    protected override AnthropicClient CreateClient(string apiKey) => new()
    {
        ApiKey = apiKey,
        Timeout = Timeout,
    };

    protected override async Task<string?> RequestTextAsync(
        AnthropicClient client,
        KasuUsoPrompt prompt,
        CancellationToken cancellationToken)
    {
        var useFallback = _options.RefusalFallback && ModelsWithServerSideFallback.Contains(_options.Model);
        BetaFallbacksParam? fallbacks = null;
        if (useFallback)
        {
            // 拒否のカテゴリに応じて Anthropic 推奨のモデルへ振り分けてもらう（"default" 形式）。
            fallbacks = new Default();
        }

        // Claude Opus 5.5 などは思考が常に有効なため thinking は指定せず、深さは effort で調整する。
        // temperature などのサンプリング系パラメーターは現行モデルで拒否されるため送らない。
        var parameters = new MessageCreateParams
        {
            Model = _options.Model,
            MaxTokens = _options.MaxTokens,
            System = prompt.Instructions,
            Messages = [new BetaUserMessageParam { Content = prompt.Input }],
            OutputConfig = _effort is { } effort ? new BetaOutputConfig { Effort = effort } : null,
            Betas = useFallback ? [ServerSideFallbackBeta] : null,
            Fallbacks = fallbacks,
        };

        BetaMessage message;
        try
        {
            message = await client.Beta.Messages.Create(parameters, cancellationToken).ConfigureAwait(false);
        }
        catch (AnthropicApiException ex)
        {
            // 401 / 429 / 529 などの種別は HTTP ステータスとして保持し、上位で文言やメトリクスに使う。
            var status = (int)ex.StatusCode;
            throw new KasuUsoGenerationException(
                GenerationFailureReason.ProviderError,
                $"Claude API がエラー応答を返しました（HTTP {status}）。",
                status,
                ex);
        }
        catch (AnthropicIOException ex)
        {
            throw new KasuUsoGenerationException(
                GenerationFailureReason.NetworkError,
                "Claude API に接続できませんでした。",
                innerException: ex);
        }
        catch (AnthropicServiceException ex)
        {
            throw new KasuUsoGenerationException(
                GenerationFailureReason.ProviderError,
                "Claude API がエラーを返しました。",
                innerException: ex);
        }

        // ここから先は HTTP としては成功しているが、嘘としては使えない応答の判別。
        // 拒否は HTTP 200 で返るため、本文を読む前に必ず停止理由を確認する。
        if (message.StopReason == BetaStopReason.Refusal)
        {
            throw new KasuUsoGenerationException(
                GenerationFailureReason.Refused,
                $"Claude が生成を拒否しました（category={message.StopDetails?.Category}）。");
        }

        if (message.StopReason == BetaStopReason.MaxTokens)
        {
            throw new KasuUsoGenerationException(
                GenerationFailureReason.Incomplete,
                "Claude の応答が出力トークンの上限で打ち切られました。");
        }

        return string.Concat(
            message.Content
                .Select(block => block.Value)
                .OfType<BetaTextBlock>()
                .Select(block => block.Text));
    }
}
