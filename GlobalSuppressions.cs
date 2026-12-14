using System.Diagnostics.CodeAnalysis;

// コード分析（AnalysisLevel=latest-all）の警告のうち、
// 提案どおりに直すと動作や配備が壊れるもの、DI の仕組み上どうしても誤検知になるものだけを理由付きで抑制する。

// CA1707: アセンブリ名とルート名前空間の「kasu_uso」。
// 改名するとビルド成果物の kasu_uso.dll（サーバーの systemd が起動する）や kasu_uso.styles.css の名前が変わり、配備が壊れる。
// アセンブリ名への警告だけを対象にする指定方法がないため、この規則はアセンブリ全体で無効になる。
[assembly: SuppressMessage("Naming", "CA1707:Identifiers should not contain underscores",
    Justification = "既存の配備が kasu_uso.dll を起動するため、アセンブリ名とルート名前空間は変えない。")]

// CA1515: MVC は public なコントローラーしか検出しないため、internal にすると /api/metricsinfo が 404 になる。
// コントローラーのコンストラクターが受け取るインターフェースも public である必要がある。
[assembly: SuppressMessage("Maintainability", "CA1515:Consider making public types internal",
    Justification = "MVC は public なコントローラーだけを検出する。",
    Scope = "type", Target = "~T:kasu_uso.Controllers.MetricsInfoController")]
[assembly: SuppressMessage("Maintainability", "CA1515:Consider making public types internal",
    Justification = "public なコントローラーのコンストラクター引数のため。",
    Scope = "type", Target = "~T:kasu_uso.Application.IMetricsCatalog")]

// CA1812: DI コンテナーやオプション（IOptions<T>）が生成するクラスは、コード上で new されないため誤検知になる。
[assembly: SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes",
    Justification = "DI コンテナーが生成する。",
    Scope = "type", Target = "~T:kasu_uso.Application.GenerateKasuUsoUseCase")]
[assembly: SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes",
    Justification = "DI コンテナーが生成する。",
    Scope = "type", Target = "~T:kasu_uso.Infrastructure.Llm.ApiKeyResolver")]
[assembly: SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes",
    Justification = "DI コンテナーが生成する。",
    Scope = "type", Target = "~T:kasu_uso.Infrastructure.Llm.OpenAiKasuUsoGenerator")]
[assembly: SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes",
    Justification = "DI コンテナーが生成する。",
    Scope = "type", Target = "~T:kasu_uso.Infrastructure.Llm.ClaudeKasuUsoGenerator")]
[assembly: SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes",
    Justification = "DI コンテナーが生成する。",
    Scope = "type", Target = "~T:kasu_uso.Infrastructure.Monitoring.PrometheusMetrics")]
[assembly: SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes",
    Justification = "オプション（IOptions<T>）として設定から生成される。",
    Scope = "type", Target = "~T:kasu_uso.Infrastructure.Llm.LlmOptions")]
[assembly: SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes",
    Justification = "オプション（IOptions<T>）として設定から生成される。",
    Scope = "type", Target = "~T:kasu_uso.Infrastructure.Llm.OpenAiOptions")]
[assembly: SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes",
    Justification = "オプション（IOptions<T>）として設定から生成される。",
    Scope = "type", Target = "~T:kasu_uso.Infrastructure.Llm.AnthropicOptions")]
