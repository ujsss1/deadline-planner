using System.Globalization;
using System.Net;
using System.Text;

namespace DeadlinePlanner;

public static class HtmlReport
{
    public static string Render(StudyPlan plan)
    {
        var firstDate = plan.Days[0].Day.Date;
        var lastDate = plan.Days[^1].Day.Date;
        long capacity = plan.Days.Sum(day => (long)day.Day.Minutes);
        long scheduled = plan.Tasks.Sum(task => (long)task.ScheduledMinutes);
        long overdue = plan.Tasks.Where(task => task.Task.Deadline < firstDate)
            .Sum(task => (long)task.RemainingMinutes);
        long shortage = plan.Tasks.Where(task => task.Task.Deadline >= firstDate && task.Task.Deadline <= lastDate)
            .Sum(task => (long)task.RemainingMinutes);
        long later = plan.Tasks.Where(task => task.Task.Deadline > lastDate)
            .Sum(task => (long)task.RemainingMinutes);

        var html = new StringBuilder();
        html.AppendLine("""
            <!doctype html>
            <html lang="ru">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>План подготовки к дедлайнам</title>
              <style>
                body { margin: 0 auto; max-width: 62rem; padding: 1.5rem; color: #15252f;
                       background: #f5f8fa; font-family: system-ui, sans-serif; line-height: 1.5; }
                h1, h2 { line-height: 1.2; }
                dl { display: grid; grid-template-columns: 1fr auto; gap: .35rem 1rem;
                     margin: 1rem 0; padding: 1rem; background: #e6eff5; }
                dd { margin: 0; font-weight: 650; }
                .table { overflow-x: auto; }
                table { width: 100%; border-collapse: collapse; background: white; }
                th, td { padding: .65rem; border-bottom: 1px solid #d5e0e7; text-align: left; }
                th { background: #e6eff5; }
                time { white-space: nowrap; }
                .warning { color: #9c2c14; font-weight: 650; }
                ul { padding-left: 1.3rem; }
              </style>
            </head>
            <body>
            <main>
              <h1>План подготовки к дедлайнам</h1>
            """);
        html.AppendLine(CultureInfo.InvariantCulture, $"  <p>Период с {FormatDate(firstDate)} по {FormatDate(lastDate)}</p>");
        html.AppendLine("  <dl>");
        html.AppendLine(CultureInfo.InvariantCulture, $"    <dt>Распределено</dt><dd>{scheduled} из {capacity} мин.</dd>");
        html.AppendLine(CultureInfo.InvariantCulture, $"    <dt>Не хватает до сроков в этом периоде</dt><dd>{shortage} мин.</dd>");
        html.AppendLine(CultureInfo.InvariantCulture, $"    <dt>Просроченная работа</dt><dd>{overdue} мин.</dd>");
        html.AppendLine(CultureInfo.InvariantCulture, $"    <dt>Остаток по задачам со сроками после периода</dt><dd>{later} мин.</dd>");
        html.AppendLine("  </dl>");
        AppendDays(html, plan.Days);
        AppendTasks(html, plan.Tasks, firstDate, lastDate);
        html.AppendLine("</main>");
        html.AppendLine("</body>");
        html.AppendLine("</html>");
        return html.ToString();
    }

    private static void AppendDays(StringBuilder html, IReadOnlyList<DayPlan> days)
    {
        html.AppendLine("  <h2>План по дням</h2>");
        html.AppendLine("  <div class=\"table\"><table>");
        html.AppendLine("    <thead><tr><th>Дата</th><th>Задачи</th><th>Занято</th><th>Свободно</th></tr></thead>");
        html.AppendLine("    <tbody>");
        foreach (var day in days)
        {
            string allocations = string.Join("<br>", day.Allocations.Select(allocation =>
                FormattableString.Invariant($"{WebUtility.HtmlEncode(allocation.Title)} — {allocation.Minutes} мин.")));
            if (allocations.Length == 0)
                allocations = "—";

            int used = day.Day.Minutes - day.FreeMinutes;
            html.AppendLine(CultureInfo.InvariantCulture,
                $"      <tr><td>{FormatDate(day.Day.Date)}</td><td>{allocations}</td><td>{used} мин.</td><td>{day.FreeMinutes} мин.</td></tr>");
        }
        html.AppendLine("    </tbody>");
        html.AppendLine("  </table></div>");
    }

    private static void AppendTasks(StringBuilder html, IReadOnlyList<TaskPlan> tasks, DateOnly first, DateOnly last)
    {
        html.AppendLine("  <h2>Состояние задач</h2>");
        if (tasks.Count == 0)
        {
            html.AppendLine("  <p>В исходном файле нет задач.</p>");
            return;
        }

        html.AppendLine("  <div class=\"table\"><table>");
        html.AppendLine("    <thead><tr><th>Задача</th><th>Срок</th><th>Запланировано</th><th>Осталось</th><th>Статус</th></tr></thead>");
        html.AppendLine("    <tbody>");
        foreach (var task in tasks)
        {
            string status = GetStatus(task, first, last);
            html.AppendLine(CultureInfo.InvariantCulture,
                $"      <tr><td>{WebUtility.HtmlEncode(task.Task.Title)}</td><td>{FormatDate(task.Task.Deadline)}</td><td>{task.ScheduledMinutes} из {task.Task.Minutes} мин.</td><td>{task.RemainingMinutes} мин.</td><td>{status}</td></tr>");
        }
        html.AppendLine("    </tbody>");
        html.AppendLine("  </table></div>");
    }

    private static string GetStatus(TaskPlan task, DateOnly first, DateOnly last)
    {
        if (task.RemainingMinutes == 0)
            return "Распределено";
        if (task.Task.Deadline < first)
            return """<strong class="warning">Срок прошёл</strong>""";
        if (task.Task.Deadline > last)
            return "Срок после периода";

        return """<strong class="warning">Не хватает времени до срока</strong>""";
    }

    private static string FormatDate(DateOnly date)
    {
        string value = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return $"<time datetime=\"{value}\">{value}</time>";
    }
}
