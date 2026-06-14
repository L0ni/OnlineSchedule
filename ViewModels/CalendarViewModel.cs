using OnlineSchedule.Models;

namespace OnlineSchedule.ViewModels
{
    public class CalendarViewModel
    {
        public DateTime SelectedMonth { get; set; }

        public DateTime PreviousMonth =>
            SelectedMonth.AddMonths(-1);

        public DateTime NextMonth =>
            SelectedMonth.AddMonths(1);

        public List<CalendarDayViewModel> Days { get; set; } = new();
    }

    public class CalendarDayViewModel
    {
        public DateTime Date { get; set; }

        public bool IsCurrentMonth { get; set; }

        public bool IsToday { get; set; }

        public bool IsWeekend { get; set; }

        public List<Lesson> Lessons { get; set; } = new();
    }
}