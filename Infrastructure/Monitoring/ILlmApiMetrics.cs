using kasu_uso.Infrastructure.Llm;

namespace kasu_uso.Infrastructure.Monitoring;

/// <summary>生成 AI の API 呼び出しそのもの（回数・所要時間・エラー）の計測。</summary>
internal interface ILlmApiMetrics
{
    void RecordCall(LlmProvider provider, string model, bool succeeded, TimeSpan duration);

    void RecordError(LlmProvider provider, string errorType);
}
