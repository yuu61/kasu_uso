using kasu_uso.Domain;

namespace kasu_uso.Application;

/// <summary>
/// キーワードと季節から「カスの嘘」を生成するユースケース。
/// </summary>
internal sealed class GenerateKasuUsoUseCase
{
    private readonly IKasuUsoGenerator _generator;
    private readonly IUsageMetrics _metrics;
    private readonly TimeProvider _timeProvider;

    public GenerateKasuUsoUseCase(
        IKasuUsoGenerator generator,
        IUsageMetrics metrics,
        TimeProvider timeProvider)
    {
        _generator = generator;
        _metrics = metrics;
        _timeProvider = timeProvider;
    }

    public async Task<GenerateKasuUsoResult> ExecuteAsync(
        GenerateKasuUsoCommand command,
        CancellationToken cancellationToken = default)
    {
        Keyword keyword;
        try
        {
            keyword = Keyword.Create(command.Keyword);
        }
        catch (DomainRuleViolationException ex)
        {
            _metrics.ErrorOccurred(ex.Code);
            return GenerateKasuUsoResult.Failed(ex.Message, ex.Code);
        }

        var seasonMonth = SeasonMonth.Parse(command.SeasonMonth);
        var prompt = KasuUsoPromptPolicy.Build(keyword, seasonMonth, _timeProvider.GetLocalNow());

        _metrics.GenerationRequested();

        try
        {
            var kasuUso = await _generator.GenerateAsync(prompt, cancellationToken).ConfigureAwait(false);
            return GenerateKasuUsoResult.Succeeded(kasuUso);
        }
        catch (KasuUsoGenerationException ex)
        {
            // API 呼び出しの失敗はインフラ層が API ごとのメトリクスに記録済み。
            // アプリケーションのエラーとしては、API を呼ぶ前に止まったキー未設定だけを数える。
            if (ex.Reason == GenerationFailureReason.MissingApiKey)
            {
                _metrics.ErrorOccurred(ex.ErrorCode);
            }

            return GenerateKasuUsoResult.Failed(DescribeFailure(ex), ex.ErrorCode);
        }
    }

    /// <summary>
    /// 失敗理由を利用者向けの文言にする。API の生のエラーメッセージは画面に出さない
    /// （詳細はインフラ層がログに残す）。
    /// </summary>
    private static string DescribeFailure(KasuUsoGenerationException failure) => failure.Reason switch
    {
        GenerationFailureReason.MissingApiKey => "API Keyが設定されていません。",
        GenerationFailureReason.Timeout => "リクエストがタイムアウトしました。",
        GenerationFailureReason.ProviderError => failure.HttpStatus switch
        {
            401 or 403 => "API Keyが無効か、権限がありません。",
            429 => "アクセスが集中しています。しばらくしてからもう一度お試しください。",
            { } status => $"APIエラーが発生しました（HTTP {status}）。",
            null => "APIエラーが発生しました。",
        },
        GenerationFailureReason.NetworkError => "生成AIに接続できませんでした。",
        GenerationFailureReason.Refused => "この内容では生成できませんでした。別のキーワードでお試しください。",
        GenerationFailureReason.Incomplete => "生成が途中で打ち切られました。もう一度お試しください。",
        GenerationFailureReason.EmptyResponse => "生成結果が空でした。もう一度お試しください。",
        _ => "想定外のエラーが発生しました。",
    };
}
