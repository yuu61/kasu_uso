namespace kasu_uso.Infrastructure.Llm;

/// <summary>嘘の生成に使う生成 AI のプロバイダー。設定 <c>Llm:Provider</c> で選ぶ。</summary>
internal enum LlmProvider
{
    OpenAI = 0,
}
