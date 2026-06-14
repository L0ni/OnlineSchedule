using System.ComponentModel.DataAnnotations;

namespace OnlineSchedule.ViewModels
{
    public class EditUserViewModel
    {
        [Required]
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Введите ФИО")]
        [StringLength(150)]
        [Display(Name = "ФИО")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Выберите роль")]
        [Display(Name = "Роль")]
        public string Role { get; set; } = string.Empty;

        [Display(Name = "Группа")]
        public int? GroupId { get; set; }
    }
}