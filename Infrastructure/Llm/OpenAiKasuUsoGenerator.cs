using kasu_uso.Domain;
using kasu_uso.Infrastructure.Monitoring;
using Microsoft.Extensions.Options;
using OpenAI.Responses;
using System.ClientModel;

// Responses API の型は OpenAI .NET SDK 上では評価用 (Experimental) 扱いで、
// SDK の更新で破壊的変更が入りうる。影響をこのファイルに閉じ込めたうえで利用する。
#pragma warning disable OPENAI001

namespace kasu_uso.Infrastructure.Llm;

/// <summary>
/// OpenAI の Responses API（<c>POST /v1/responses</c>）で嘘を生成する。
/// </summary>
internal sealed class OpenAiKasuUsoGenerator : LlmKasuUsoGenerator<ResponsesClient>
{
    private static readonly string[] KeyNames = ["OPENAI_API_KEY", "OpenAI:ApiKey"];

    private readonly OpenAiOptions _options;

    public OpenAiKasuUsoGenerator(
        ApiKeyResolver apiKeys,
        ILlmApiMetrics metrics,
        IOptions<LlmOptions> llmOptions,
        IOptions<OpenAiOptions> options,
        ILogger<OpenAiKasuUsoGenerator> logger)
        : base(apiKeys, metrics, llmOptions.Value, logger)
    {
        _options = options.Value;
    }

    protected override LlmProvider Provider => LlmProvider.OpenAI;

    protected override string Model => _options.Model;

    protected override IReadOnlyList<string> ApiKeyConfigurationKeys => KeyNames;

    protected override ResponsesClient CreateClient(string apiKey) => new(new ApiKeyCredential(apiKey));

    protected override async Task<string?> RequestTextAsync(
        ResponsesClient client,
        KasuUsoPrompt prompt,
        CancellationToken cancellationToken)
    {
        var options = new CreateResponseOptions
        {
            Model = _options.Model,
            Instructions = prompt.Instructions,
            MaxOutputTokenCount = _options.MaxOutputTokens,

            // 単発の生成で後から参照しないため、OpenAI 側に応答を保存させない（既定では保存される）。
            StoredOutputEnabled = false,
        };
        options.InputItems.Add(ResponseItem.CreateUserMessageItem(prompt.Input));

        if (!string.IsNullOrWhiteSpace(_options.ReasoningEffort))
        {
            options.ReasoningOptions = new ResponseReasoningOptions
            {
                // API が受け付ける値は小文字（none / low / ...）なので、大文字ではなく小文字にそろえる。
#pragma warning disable CA1308
                ReasoningEffortLevel = new ResponseReasoningEffortLevel(
                    _options.ReasoningEffort.Trim().ToLowerInvariant()),
#pragma warning restore CA1308
            };
        }

        ResponseResult response;
        try
        {
            response = (await client.CreateResponseAsync(options, cancellationToken).ConfigureAwait(false)).Value;
        }
        catch (ClientResultException ex) when (ex.Status == 0)
        {
            // HTTP 応答そのものが得られなかった。
            throw new KasuUsoGenerationException(
                GenerationFailureReason.NetworkError,
                "OpenAI API に接続できませんでした。",
                innerException: ex);
        }
        catch (ClientResultException ex)
        {
            throw new KasuUsoGenerationException(
                GenerationFailureReason.ProviderError,
                $"OpenAI API がエラー応答を返しました（HTTP {ex.Status}）。",
                ex.Status,
                ex);
        }

        // ここから先は HTTP としては成功しているが、嘘としては使えない応答の判別。
        if (response.Status == ResponseStatus.Incomplete)
        {
            throw new KasuUsoGenerationException(
                GenerationFailureReason.Incomplete,
                $"OpenAI の応答が途中で打ち切られました（{response.IncompleteStatusDetails?.Reason}）。");
        }

        if (response.Status == ResponseStatus.Failed)
        {
            throw new KasuUsoGenerationException(
                GenerationFailureReason.ProviderError,
                $"OpenAI での生成が失敗しました（{response.Error?.Code}: {response.Error?.Message}）。");
        }

        var refused = response.OutputItems
            .OfType<MessageResponseItem>()
            .SelectMany(message => message.Content)
            .Any(part => part.Kind == ResponseContentPartKind.Refusal);
        if (refused)
        {
            throw new KasuUsoGenerationException(
                GenerationFailureReason.Refused,
                "OpenAI のモデルが生成を拒否しました。");
        }

        return response.GetOutputText();
    }
}
