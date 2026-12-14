namespace kasu_uso.Domain;

/// <summary>
/// 生成 AI への依頼内容。特定のプロバイダーの API 形式には依存しない。
/// </summary>
/// <param name="Instructions">守らせるルール（システム指示）。</param>
/// <param name="Input">利用者由来の入力。指示ではなく参考情報として渡す。</param>
internal sealed record KasuUsoPrompt(string Instructions, string Input);
