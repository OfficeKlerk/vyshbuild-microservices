using VyshBuild.Analyze;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using VyshBuild.Analyze.Application;
using VyshBuild.Analyze.Domain;
using VyshBuild.Analyze.Domain.Rules;
using VyshBuild.Analyze.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

string dataDir = builder.Configuration["Storage:DataDirectory"] ?? "data";
string storeUrl = builder.Configuration["Store:BaseUrl"] ?? "http://localhost:5082";

//регистрация зависимостей
builder.Services.AddSingleton<IReportRepository>(new JsonReportRepository(Path.Combine(dataDir, "reports.json")));

//http-клиент к store с адресом и таймаутом
builder.Services.AddHttpClient<IStoreClient, HttpStoreClient>(client =>
{
    client.BaseAddress = new Uri(storeUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

//правила проверки: порядок регистрации = порядок проверки
builder.Services.AddSingleton<IBuildRule, NotEmptyRule>();
builder.Services.AddSingleton<IBuildRule, ZipArchiveRule>();
builder.Services.AddSingleton<IBuildRule, ProjectFileRule>();
builder.Services.AddSingleton<IBuildRule, EntryPointRule>();

//scoped, а не singleton: сервис держит http-клиент, а его AddHttpClient создаёт на каждый запрос
builder.Services.AddScoped<ReportService>();

//статус в ответах api строкой ("Failed"), а не числом
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

//проверить сдачу: скачать файл из store, прогнать правила, сохранить и вернуть отчёт
app.MapPost("/reports", async (CheckRequest request, ReportService service) =>
{
    if (request.SubmissionId == Guid.Empty)
    {
        return Results.BadRequest(new { error = "submissionId is required." });
    }

    BuildReport? report = await service.CheckAsync(request.SubmissionId);
    if (report is null)
    {
        return Results.NotFound(new { error = $"Submission {request.SubmissionId} not found in store." });
    }

    //отчёт Error тоже 201: он создан и сохранён, а причина видна в status и details
    return Results.Created($"/reports/{report.SubmissionId}", report);
});

//получить отчёт по id сдачи
app.MapGet("/reports/{submissionId:guid}", (Guid submissionId, ReportService service) =>
{
    BuildReport? report = service.GetBySubmissionId(submissionId);
    if (report is null)
    {
        return Results.NotFound(new { error = $"Report for submission {submissionId} not found." });
    }

    return Results.Ok(report);
});

//отчёты по списку сдач одним запросом, для сводки по заданию: ?submissionIds=a,b,c
app.MapGet("/reports", (string? submissionIds, ReportService service) =>
{
    if (string.IsNullOrWhiteSpace(submissionIds))
    {
        return Results.BadRequest(new { error = "Query parameter submissionIds is required." });
    }

    List<Guid> ids = new List<Guid>();
    foreach (string part in submissionIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        if (!Guid.TryParse(part, out Guid id))
        {
            return Results.BadRequest(new { error = $"'{part}' is not a valid submission id." });
        }

        ids.Add(id);
    }

    //сдачи без отчёта просто не попадут в ответ, gateway покажет их как непроверенные
    return Results.Ok(service.GetBySubmissionIds(ids));
});

app.Run();
