using kasu_uso.Domain;

namespace kasu_uso.Application;

/// <summary>
/// 利用状況を計測するためのポート。計測基盤（Prometheus など）はインフラ層が実装する。
/// </summary>
internal interface IUsageMetrics
{
    void SessionStarted(string sessionId);

    void SessionEnded(string sessionId);

    void PageLoaded(TimeSpan duration);

    void SeasonMonthSelected(SeasonMonth seasonMonth);

    void ShareButtonClicked(string platform);

    /// <summary>嘘の生成が依頼された（生成ボタンが押され、メッセージが送信された）。</summary>
    void GenerationRequested();

    void ErrorOccurred(string errorType);
}
