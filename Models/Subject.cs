using System.ComponentModel.DataAnnotations;

namespace OnlineSchedule.Models
{
    public class Subject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Введите название предмета")]
        [Display(Name = "Предмет")]
        public string Name { get; set; }

        public List<Lesson>? Lessons { get; set; }
    }
}
