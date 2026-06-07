using System.ComponentModel.DataAnnotations;

namespace OnlineSchedule.Models
{
    public class Group
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Введите название группы")]
        [Display(Name = "Группа")]
        public string Name { get; set; }

        public List<Lesson>? Lessons { get; set; }
    }
}
