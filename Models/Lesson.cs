using System.ComponentModel.DataAnnotations;

namespace OnlineSchedule.Models
{
    public class Lesson
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Выберите группу")]
        [Display(Name = "Группа")]
        public int GroupId { get; set; }
        public Group? Group { get; set; }

        [Required(ErrorMessage = "Выберите преподавателя")]
        [Display(Name = "Преподаватель")]
        public int TeacherId { get; set; }
        public Teacher? Teacher { get; set; }

        [Required(ErrorMessage = "Выберите предмет")]
        [Display(Name = "Предмет")]
        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }

        [Required(ErrorMessage = "Выберите аудиторию")]
        [Display(Name = "Аудитория")]
        public int RoomId { get; set; }
        public Room? Room { get; set; }

        [Required(ErrorMessage = "Введите дату")]
        [Display(Name = "Дата")]
        public DateTime Date { get; set; }

        [Required(ErrorMessage = "Введите время начала")]
        [Display(Name = "Время начала")]
        public TimeSpan StartTime { get; set; }

        [Required(ErrorMessage = "Введите время окончания")]
        [Display(Name = "Время окончания")]
        public TimeSpan EndTime { get; set; }
    }
}
