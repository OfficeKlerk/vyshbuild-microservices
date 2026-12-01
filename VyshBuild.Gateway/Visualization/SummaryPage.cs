using System.Net;
using System.Text;
using VyshBuild.Gateway.Contracts;

namespace VyshBuild.Gateway.Visualization;

//html-сводка по заданию: карточка билда на каждую сдачу
public static class SummaryPage
{
    public static string Render(AssignmentSummary summary)
    {
        StringBuilder cards = new StringBuilder();
        foreach (SummaryRow row in summary.Submissions)
        {
            cards.Append($"""
                <article class="card {Css(row.Status)}">
                  <header>
                    <span class="badge">{Encode(Label(row.Status))}</span>
                    <strong>{Encode(row.LastName)} {Encode(row.FirstName)}</strong>
                  </header>
                  <p class="meta">{Encode(row.FileName)} · сдано {row.SubmittedAt:yyyy-MM-dd HH:mm} UTC</p>
                  <ul>{string.Concat(row.Details.Select(d => $"<li>{Encode(d)}</li>"))}</ul>
                  <p class="meta">id: {row.SubmissionId}</p>
                </article>
                """);
        }

        string warning = summary.Warning is null ? "" : $"<p class=\"warning\">{Encode(summary.Warning)}</p>";
        string empty = summary.Total == 0 ? "<p>По этому заданию сдач пока нет.</p>" : "";

        //все строки от студентов проходят через Encode: имя вида <script> не выполнится
        return $$"""
            <!doctype html>
            <html lang="ru">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>ВышBuild · {{Encode(summary.AssignmentId)}}</title>
              <style>
                body { font-family: system-ui, sans-serif; margin: 0 auto; max-width: 900px; padding: 16px; background: #f6f7f9; color: #1d1f23; }
                h1 { margin-bottom: 4px; }
                .total { color: #555; margin-top: 0; }
                .warning { background: #fff4d6; border: 1px solid #e8c45c; padding: 8px 12px; border-radius: 8px; }
                .grid { display: grid; gap: 12px; grid-template-columns: repeat(auto-fill, minmax(260px, 1fr)); }
                .card { background: #fff; border-radius: 10px; padding: 12px 14px; border-left: 6px solid #999; box-shadow: 0 1px 3px rgba(0,0,0,.08); }
                .card header { display: flex; gap: 8px; align-items: center; }
                .badge { font-size: 12px; font-weight: 600; padding: 2px 8px; border-radius: 999px; background: #eee; }
                .ok { border-left-color: #2e9e5b; } .ok .badge { background: #d9f2e3; color: #1d6b3d; }
                .fail { border-left-color: #d64545; } .fail .badge { background: #fbe0e0; color: #8f2424; }
                .error { border-left-color: #e0a020; } .error .badge { background: #fff0cc; color: #7a5300; }
                .meta { color: #666; font-size: 13px; margin: 6px 0; word-break: break-all; }
                ul { padding-left: 18px; margin: 6px 0; font-size: 14px; }
              </style>
            </head>
            <body>
              <h1>Задание {{Encode(summary.AssignmentId)}}</h1>
              <p class="total">Сдач: {{summary.Total}} · собралось: {{summary.Successful}}</p>
              {{warning}}
              {{empty}}
              <section class="grid">{{cards}}</section>
            </body>
            </html>
            """;
    }

    private static string Encode(string text)
    {
        return WebUtility.HtmlEncode(text);
    }

    private static string Css(string status)
    {
        return status switch
        {
            "Success" => "ok",
            "Failed" => "fail",
            _ => "error"
        };
    }

    private static string Label(string status)
    {
        return status switch
        {
            "Success" => "собралось",
            "Failed" => "не собралось",
            "Error" => "ошибка проверки",
            "NotChecked" => "не проверялось",
            _ => "статус неизвестен"
        };
    }
}
