using kasu_uso.Application;
using Microsoft.AspNetCore.Mvc;

namespace kasu_uso.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MetricsInfoController : ControllerBase
{
    private readonly IMetricsCatalog _metricsCatalog;

    public MetricsInfoController(IMetricsCatalog metricsCatalog)
    {
        _metricsCatalog = metricsCatalog;
    }

    [HttpGet]
    public IActionResult GetMetricsInfo()
    {
        var metricsInfo = _metricsCatalog.GetMetricsInfo();
        return Ok(new
        {
            message = "以下のPrometheusメトリクスが利用可能です。/metricsエンドポイントで確認できます。",
            metrics = metricsInfo,
            endpoints = new
            {
                prometheus_metrics = "/metrics",
                metrics_info = "/api/metricsinfo"
            }
        });
    }
}
