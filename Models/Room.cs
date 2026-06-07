using System.ComponentModel.DataAnnotations;

namespace OnlineSchedule.Models
{
    public class Room
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Введите номер аудитории")]
        [Display(Name = "Аудитория")]
        public string Name { get; set; }

        public List<Lesson>? Lessons { get; set; }
    }
}
