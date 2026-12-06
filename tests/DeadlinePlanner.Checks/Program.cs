using System.Text.Json;
using DeadlinePlanner;

(string Name, Action Run)[] checks =
[
    ("Ближайший дедлайн получает минуты первым", CheckDeadlinePriority),
    ("Равные дедлайны сохраняют порядок из файла", CheckEqualDeadlines),
    ("Длинная задача делится между днями в пределах лимитов", CheckSplitAcrossDays),
    ("Просрочка и остаток не попадают в дни после дедлайна", CheckDeadlineBoundary),
    ("Пустой список задач сохраняет всё свободное время", CheckEmptyPlan),
    ("JSON отклоняет повторные даты и даты неверного формата", CheckDateValidation),
    ("JSON отклоняет ошибки в названиях и длительности", CheckTaskValidation),
    ("HTML отражает остаток и безопасно выводит название задачи", CheckReport)
];

int failures = 0;
foreach (var check in checks)
{
    try
    {
        check.Run();
        Console.WriteLine($"[OK] {check.Name}");
    }
    catch (Exception error)
    {
        failures++;
        Console.Error.WriteLine($"[FAIL] {check.Name}. {error}");
    }
}

Console.WriteLine($"Успешно {checks.Length - failures} из {checks.Length} проверок.");
return failures == 0 ? 0 : 1;

static void CheckDeadlinePriority()
{
    var plan = Planner.Create(new PlanInput(
        [Day(7, 45), Day(8, 30)],
        [TaskDue("Реферат", 8, 30), TaskDue("Лабораторная", 7, 45)]));

    Equal(new Allocation("Лабораторная", 45), plan.Days[0].Allocations.Single());
    Equal(new Allocation("Реферат", 30), plan.Days[1].Allocations.Single());
}

static void CheckEqualDeadlines()
{
    var plan = Planner.Create(new PlanInput(
        [Day(7, 45)],
        [TaskDue("Сначала", 7, 30), TaskDue("Потом", 7, 30)]));

    Equal(new Allocation("Сначала", 30), plan.Days[0].Allocations[0]);
    Equal(new Allocation("Потом", 15), plan.Days[0].Allocations[1]);
    Equal(15, plan.Tasks[1].RemainingMinutes);
}

static void CheckSplitAcrossDays()
{
    var plan = Planner.Create(new PlanInput(
        [Day(9, 45), Day(7, 40), Day(8, 0)],
        [TaskDue("Доклад", 9, 60)]));

    Equal(40, plan.Days[0].Allocations.Single().Minutes);
    Equal(0, plan.Days[0].FreeMinutes);
    Equal(0, plan.Days[1].Allocations.Count);
    Equal(20, plan.Days[2].Allocations.Single().Minutes);
    Equal(25, plan.Days[2].FreeMinutes);
    Equal(0, plan.Tasks[0].RemainingMinutes);
}

static void CheckDeadlineBoundary()
{
    var plan = Planner.Create(new PlanInput(
        [Day(7, 25), Day(9, 90)],
        [TaskDue("Просроченная", 6, 20), TaskDue("Срок сегодня", 7, 40), TaskDue("Срок после периода", 11, 120)]));

    Equal(0, plan.Tasks[0].ScheduledMinutes);
    Equal(25, plan.Tasks[1].ScheduledMinutes);
    Equal(15, plan.Tasks[1].RemainingMinutes);
    Equal(new Allocation("Срок после периода", 90), plan.Days[1].Allocations.Single());
    Equal(30, plan.Tasks[2].RemainingMinutes);
}

static void CheckEmptyPlan()
{
    var input = PlanInputReader.Parse("""{"days":[{"date":"2026-12-07","minutes":120}],"tasks":[]}""");
    var plan = Planner.Create(input);

    Equal(0, plan.Tasks.Count);
    Equal(120, plan.Days[0].FreeMinutes);
    Contains("В исходном файле нет задач.", HtmlReport.Render(plan));
}

static void CheckDateValidation()
{
    Rejects<InvalidDataException>("""
        {"days":[{"date":"2026-12-07","minutes":30},{"date":"2026-12-07","minutes":60}],"tasks":[]}
        """, "повторяется");
    Rejects<JsonException>("""
        {"days":[{"date":"2026-02-30","minutes":30}],"tasks":[]}
        """, "days[0].date");
    Rejects<InvalidDataException>("""
        {"days":[{"date":"2026-12-07","minutes":1441}],"tasks":[]}
        """, "1440");
}

static void CheckTaskValidation()
{
    Rejects<InvalidDataException>("""
        {"days":[{"date":"2026-12-07","minutes":30}],"tasks":[{"title":"  ","deadline":"2026-12-07","minutes":30}]}
        """, "название");
    Rejects<InvalidDataException>("""
        {"days":[{"date":"2026-12-07","minutes":30}],"tasks":[{"title":"Доклад","deadline":"2026-12-07","minutes":0}]}
        """, "больше нуля");
    Rejects<JsonException>("""
        {"days":[{"date":"2026-12-07","minutes":30}],"tasks":[{"title":"Доклад","minutes":30}]}
        """, "deadline");
}

static void CheckReport()
{
    var plan = Planner.Create(new PlanInput(
        [Day(7, 25), Day(9, 20)],
        [TaskDue("Старая", 6, 5), TaskDue("<C#>", 7, 40), TaskDue("Поздняя", 11, 30)]));

    string html = HtmlReport.Render(plan);
    Contains("&lt;C#&gt;", html);
    Contains("45 из 45 мин.", html);
    Contains("Не хватает до сроков в этом периоде</dt><dd>15 мин.", html);
    Contains("Просроченная работа</dt><dd>5 мин.", html);
    Contains("Остаток по задачам со сроками после периода</dt><dd>10 мин.", html);
}

static AvailableDay Day(int day, int minutes) => new(new DateOnly(2026, 12, day), minutes);

static StudyTask TaskDue(string title, int day, int minutes) => new(title, new DateOnly(2026, 12, day), minutes);

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"Ожидалось «{expected}», получено «{actual}».");
}

static void Contains(string expected, string actual)
{
    if (!actual.Contains(expected, StringComparison.Ordinal))
        throw new InvalidOperationException($"В результате отсутствует фрагмент «{expected}». Получено «{actual}».");
}

static void Rejects<T>(string json, string expectedMessage) where T : Exception
{
    try
    {
        PlanInputReader.Parse(json);
    }
    catch (T error)
    {
        Contains(expectedMessage, error.Message);
        return;
    }

    throw new InvalidOperationException($"Ожидалось исключение {typeof(T).Name} для входа {json}");
}
