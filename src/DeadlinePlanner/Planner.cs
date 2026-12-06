namespace DeadlinePlanner;

public sealed record Allocation(string Title, int Minutes);

public sealed record DayPlan(AvailableDay Day, IReadOnlyList<Allocation> Allocations, int FreeMinutes);

public sealed record TaskPlan(StudyTask Task, int ScheduledMinutes)
{
    public int RemainingMinutes => Task.Minutes - ScheduledMinutes;
}

public sealed record StudyPlan(IReadOnlyList<DayPlan> Days, IReadOnlyList<TaskPlan> Tasks);

public static class Planner
{
    public static StudyPlan Create(PlanInput input)
    {
        var days = input.Days.OrderBy(day => day.Date).ToArray();
        var freeMinutes = days.Select(day => day.Minutes).ToArray();
        var allocations = days.Select(_ => new List<Allocation>()).ToArray();
        var tasks = new List<TaskPlan>();

        // OrderBy сохраняет порядок из файла у задач с одинаковым сроком.
        foreach (var task in input.Tasks.OrderBy(task => task.Deadline))
        {
            int remaining = task.Minutes;
            for (int i = 0; i < days.Length && days[i].Date <= task.Deadline && remaining > 0; i++)
            {
                int minutes = Math.Min(remaining, freeMinutes[i]);
                if (minutes == 0)
                    continue;

                allocations[i].Add(new Allocation(task.Title, minutes));
                freeMinutes[i] -= minutes;
                remaining -= minutes;
            }

            tasks.Add(new TaskPlan(task, task.Minutes - remaining));
        }

        var dayPlans = days.Select((day, i) => new DayPlan(day, allocations[i], freeMinutes[i])).ToArray();
        return new StudyPlan(dayPlans, tasks);
    }
}
