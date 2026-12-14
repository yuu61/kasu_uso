using kasu_uso.Application;
using kasu_uso.Components;
using kasu_uso.Infrastructure;
using kasu_uso.Infrastructure.Configuration;
using Prometheus;

// 作業ディレクトリ（appsettings.json と同じ場所）の .env を環境変数として読み込む。
// 設定の組み立てより前に読むことで、.env の値は本物の環境変数と同じ扱いになる。
// すでに設定されている環境変数は上書きしない。
var dotEnv = DotEnvFile.Load(Path.Combine(Directory.GetCurrentDirectory(), DotEnvFile.DefaultFileName));

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddControllers();

// ユースケース（アプリケーション層）と、生成AI・メトリクスの実装（インフラ層）を登録
builder.Services.AddKasuUsoApplication();
builder.Services.AddKasuUsoInfrastructure();

var app = builder.Build();

dotEnv.WriteTo(app.Logger);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseRouting();

// HTTPリクエストメトリクスを収集
app.UseHttpMetrics();

app.MapMetrics();
app.MapControllers();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
