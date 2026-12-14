namespace kasu_uso.Domain;

/// <summary>
/// 依頼内容から「カスの嘘」を生成するドメインサービス。
/// 実装（どの生成 AI を使うか）はインフラ層が提供する。
/// </summary>
internal interface IKasuUsoGenerator
{
    /// <exception cref="KasuUsoGenerationException">生成できなかった場合。</exception>
    /// <exception cref="OperationCanceledException">呼び出し元がキャンセルした場合。</exception>
    Task<KasuUso> GenerateAsync(KasuUsoPrompt prompt, CancellationToken cancellationToken = default);
}
