using System.ComponentModel.DataAnnotations;

namespace OnlineSchedule.Models
{
    public class Teacher
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Введите ФИО преподавателя")]
        [Display(Name = "Преподаватель")]
        public string FullName { get; set; }

        public List<Lesson>? Lessons { get; set; }
    }
}
