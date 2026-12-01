using Microsoft.AspNetCore.Mvc;
using VyshBuild.Gateway.Clients;
using VyshBuild.Gateway.Contracts;
using VyshBuild.Gateway.Orchestration;
using VyshBuild.Gateway.Visualization;

var builder = WebApplication.CreateBuilder(args);

string storeUrl = builder.Configuration["Services:StoreUrl"] ?? "http://localhost:5082";
string analyzeUrl = builder.Configuration["Services:AnalyzeUrl"] ?? "http://localhost:5211";

//регистрация зависимостей
builder.Services.AddHttpClient<StoreClient>(client =>
{
    client.BaseAddress = new Uri(storeUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

//таймаут больше, чем у analyze к store (10 с), иначе gateway сдастся раньше, чем analyze вернёт отчёт Error
builder.Services.AddHttpClient<AnalyzeClient>(client =>
{
    client.BaseAddress = new Uri(analyzeUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddScoped<SubmissionOrchestrator>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

//swagger включён всегда: в docker нет режима Development, а api нужно показать
app.UseSwagger();
app.UseSwaggerUI();
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

//сдать работу: сохранить в store и сразу проверить в analyze
app.MapPost("/submissions", async (IFormFile? file, [FromForm] string firstName, [FromForm] string lastName,
    [FromForm] string assignmentId, SubmissionOrchestrator orchestrator) =>
{
    if (file is null)
    {
        return Results.BadRequest(new { error = "File is required." });
    }

    return await Handle(async () =>
    {
        using Stream content = file.OpenReadStream();
        SubmitResponse response = await orchestrator.SubmitAsync(firstName, lastName, assignmentId, file.FileName, content);
        return Results.Created($"/assignments/{assignmentId}/reports", response);
    });
})
.DisableAntiforgery()
.WithTags("Student")
.WithSummary("Сдать работу: сохранить файл и сразу проверить сборку")
.Produces<SubmitResponse>(StatusCodes.Status201Created);

//сводка по заданию для преподавателя
app.MapGet("/assignments/{assignmentId}/reports", async (string assignmentId, SubmissionOrchestrator orchestrator) =>
{
    return await Handle(async () => Results.Ok(await orchestrator.GetSummaryAsync(assignmentId)));
})
.WithTags("Teacher")
.WithSummary("Сводка по заданию: статусы и флаг успешной проверки по всем сдачам")
.Produces<AssignmentSummary>();

//та же сводка html-страницей с карточками билдов
app.MapGet("/assignments/{assignmentId}/reports/view", async (string assignmentId, SubmissionOrchestrator orchestrator) =>
{
    return await Handle(async () =>
        Results.Content(SummaryPage.Render(await orchestrator.GetSummaryAsync(assignmentId)), "text/html; charset=utf-8"));
})
.WithTags("Teacher")
.WithSummary("Сводка по заданию html-страницей (открыть в браузере)");

app.Run();

//сбой внутреннего сервиса -> понятный ответ клиенту с кодом и текстом
static async Task<IResult> Handle(Func<Task<IResult>> action)
{
    try
    {
        return await action();
    }
    catch (ServiceException ex)
    {
        return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode);
    }
}
