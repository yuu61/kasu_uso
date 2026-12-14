namespace kasu_uso.Application;

/// <summary>
/// 公開しているメトリクスの一覧（分類名 → メトリクス名）を提供するポート。
/// </summary>
public interface IMetricsCatalog
{
    IReadOnlyDictionary<string, string> GetMetricsInfo();
}
