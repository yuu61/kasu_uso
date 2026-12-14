namespace kasu_uso.Domain;

/// <summary>嘘を生成できなかった理由。</summary>
internal enum GenerationFailureReason
{
    /// <summary>API キーが設定されていない。</summary>
    MissingApiKey,

    /// <summary>制限時間内に応答が得られなかった。</summary>
    Timeout,

    /// <summary>生成 AI の API がエラー応答を返した。</summary>
    ProviderError,

    /// <summary>生成 AI の API に到達できなかった。</summary>
    NetworkError,

    /// <summary>生成 AI が安全上の理由などで生成を拒否した。</summary>
    Refused,

    /// <summary>出力が上限に達するなどして途中で打ち切られた。</summary>
    Incomplete,

    /// <summary>応答は成功したが本文が空だった。</summary>
    EmptyResponse,

    /// <summary>上記のいずれにも当てはまらない失敗。</summary>
    Unknown,
}

/// <summary>
/// <see cref="IKasuUsoGenerator"/> が嘘を生成できなかったことを表す例外。
/// </summary>
internal sealed class KasuUsoGenerationException : Exception
{
    public KasuUsoGenerationException(
        GenerationFailureReason reason,
        string message,
        int? httpStatus = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Reason = reason;
        HttpStatus = httpStatus;
    }

    // 以下は例外型の標準コンストラクター（CA1032）。理由は Unknown になる。
    public KasuUsoGenerationException()
        : this(GenerationFailureReason.Unknown, "嘘を生成できませんでした。")
    {
    }

    public KasuUsoGenerationException(string message)
        : this(GenerationFailureReason.Unknown, message)
    {
    }

    public KasuUsoGenerationException(string message, Exception innerException)
        : this(GenerationFailureReason.Unknown, message, innerException: innerException)
    {
    }

    public GenerationFailureReason Reason { get; }

    /// <summary><see cref="GenerationFailureReason.ProviderError"/> の場合の HTTP ステータス。</summary>
    public int? HttpStatus { get; }

    /// <summary>メトリクスやログで使う機械可読なコード。</summary>
    public string ErrorCode => Reason switch
    {
        GenerationFailureReason.MissingApiKey => "missing_api_key",
        GenerationFailureReason.Timeout => "timeout",
        GenerationFailureReason.ProviderError => HttpStatus is { } status ? $"http_{status}" : "provider_error",
        GenerationFailureReason.NetworkError => "network_error",
        GenerationFailureReason.Refused => "refusal",
        GenerationFailureReason.Incomplete => "incomplete",
        GenerationFailureReason.EmptyResponse => "empty_response",
        _ => "unknown_error",
    };
}
