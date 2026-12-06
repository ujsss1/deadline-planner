using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeadlinePlanner;

public sealed record AvailableDay(DateOnly Date, int Minutes);

public sealed record StudyTask(string Title, DateOnly Deadline, int Minutes);

public sealed record PlanInput(List<AvailableDay> Days, List<StudyTask> Tasks);

public static class PlanInputReader
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        NumberHandling = JsonNumberHandling.Strict
    };

    public static PlanInput Parse(string json)
    {
        var input = JsonSerializer.Deserialize<PlanInput>(json, Options);
        if (input?.Days is null || input.Days.Count == 0)
            throw new InvalidDataException("Укажи хотя бы один день в days.");
        if (input.Tasks is null)
            throw new InvalidDataException("В tasks должен быть массив задач, он может быть пустым.");

        var dates = new HashSet<DateOnly>();
        foreach (var day in input.Days)
        {
            if (day is null || day.Minutes is < 0 or > 1440)
                throw new InvalidDataException("У каждого дня должно быть от 0 до 1440 свободных минут.");
            if (!dates.Add(day.Date))
                throw new InvalidDataException($"Дата {day.Date:yyyy-MM-dd} повторяется в days.");
        }

        var titles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var task in input.Tasks)
        {
            if (task is null || string.IsNullOrWhiteSpace(task.Title) || task.Title.Any(char.IsControl))
                throw new InvalidDataException("У каждой задачи должно быть однострочное название.");
            if (!titles.Add(task.Title.Trim()))
                throw new InvalidDataException($"Название «{task.Title}» повторяется в tasks.");
            if (task.Minutes <= 0)
                throw new InvalidDataException($"У задачи «{task.Title}» должно быть больше нуля минут работы.");
        }

        return input;
    }
}
