using System.Text;
using System.Text.Json;
using DeadlinePlanner;

Console.OutputEncoding = Encoding.UTF8;

if (args.Length != 2)
{
    Console.Error.WriteLine("Запуск: DeadlinePlanner <план.json> <новый-отчёт.html>");
    return 2;
}

try
{
    var input = PlanInputReader.Parse(File.ReadAllText(args[0]));
    var plan = Planner.Create(input);
    string report = HtmlReport.Render(plan);

    string reportPath = Path.GetFullPath(args[1]);
    Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
    using (var file = File.Open(reportPath, FileMode.CreateNew))
    using (var writer = new StreamWriter(file))
    {
        writer.Write(report);
    }

    Console.WriteLine($"Задач: {plan.Tasks.Count}. Запланировано: {plan.Tasks.Sum(task => (long)task.ScheduledMinutes)} мин.");
    Console.WriteLine($"Отчёт создан: {reportPath}");
    return 0;
}
catch (Exception error) when (error is JsonException or InvalidDataException
    or IOException or UnauthorizedAccessException or ArgumentException)
{
    Console.Error.WriteLine($"Не удалось создать план. {error.Message}");
    return 1;
}
