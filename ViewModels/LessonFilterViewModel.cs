using Microsoft.AspNetCore.Mvc.Rendering;
using OnlineSchedule.Models;

namespace OnlineSchedule.ViewModels
{
    public class LessonFilterViewModel
    {
        public List<Lesson> Lessons { get; set; } = new();

        public int? GroupId { get; set; }
        public int? TeacherId { get; set; }
        public int? SubjectId { get; set; }
        public DateTime? Date { get; set; }

        public bool IsAdmin { get; set; }

        public SelectList? Groups { get; set; }
        public SelectList? Teachers { get; set; }
        public SelectList? Subjects { get; set; }
    }
}
