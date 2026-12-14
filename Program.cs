using kasu_uso.Application;
using kasu_uso.Components;
using kasu_uso.Infrastructure;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddControllers();

// ユースケース（アプリケーション層）と、生成AI・メトリクスの実装（インフラ層）を登録
builder.Services.AddKasuUsoApplication();
builder.Services.AddKasuUsoInfrastructure();

var app = builder.Build();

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
