using Microsoft.AspNetCore.Mvc;
using VyshBuild.Store.Application;
using VyshBuild.Store.Domain;
using VyshBuild.Store.Infrastructure;
var builder = WebApplication.CreateBuilder(args);

string dataDir = builder.Configuration["Storage:DataDirectory"] ?? "data";

//регистрация зависимостей
builder.Services.AddSingleton<ISubmissionRepository>(new JsonSubmissionRepository(Path.Combine(dataDir, "submissions.json")));
builder.Services.AddSingleton<IFileStorage>(new DiskFileStorage(Path.Combine(dataDir, "files")));
builder.Services.AddSingleton<SubmissionService>();

var app = builder.Build();

//принять сдачу: сохранить файл и запись
app.MapPost("/submissions", (IFormFile? file, [FromForm] string firstName, [FromForm] string lastName,
    [FromForm] string assignmentId, SubmissionService service) =>
{
    if (file is null)
    {
        return Results.BadRequest(new { error = "File is required." });
    }

    Submission submission;
    try
    {
        using Stream content = file.OpenReadStream();
        submission = service.Submit(firstName, lastName, assignmentId, file.FileName, content);
    }
    catch (ArgumentException e)
    {
        return Results.BadRequest(new { error = e.Message });
    }

    return Results.Created($"/submissions/{submission.Id}", submission);
}).DisableAntiforgery();

//получить сдачу по id
app.MapGet("/submissions/{id:guid}", (Guid id, SubmissionService service) =>
{
    Submission? submission = service.GetById(id);
    if (submission is null)
    {
        return Results.NotFound(new { error = $"Submission {id} not found." });
    }
    return Results.Ok(submission);
});

//скачать файл сдачи под оригинальным именем
app.MapGet("/submissions/{id:guid}/file", (Guid id, SubmissionService service) =>
{
    SubmissionFile? file = service.GetFile(id);
    if (file is null)
    {
        return Results.NotFound(new { error = $"File of submission {id} not found." });
    }
    
    return Results.File(file.Content, "application/octet-stream", file.FileName);
});

//сдачи по заданию, для сводки преподавателю
app.MapGet("/submissions", (string? assignmentId, SubmissionService service) =>
{
    if (string.IsNullOrWhiteSpace(assignmentId))
    {
        return Results.BadRequest(new { error = "Query parameter assignmentId is required." });
    }

    return Results.Ok(service.GetByAssignment(assignmentId));
});

app.Run();
