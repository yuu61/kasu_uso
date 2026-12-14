namespace kasu_uso.Infrastructure.Llm;

/// <summary>嘘の生成に使う生成 AI のプロバイダー。設定 <c>Llm:Provider</c> で選ぶ。</summary>
internal enum LlmProvider
{
    OpenAI = 0,

    Anthropic = 1,

    /// <summary>設定に "Claude" と書いても <see cref="Anthropic"/> として扱うための別名。</summary>
    Claude = Anthropic,
}
