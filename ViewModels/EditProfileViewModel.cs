using System.ComponentModel.DataAnnotations;

namespace OnlineSchedule.ViewModels
{
    public class EditProfileViewModel
    {
        [Required(ErrorMessage = "Введите ФИО")]
        [StringLength(
            150,
            MinimumLength = 2,
            ErrorMessage = "ФИО должно содержать от 2 до 150 символов")]
        [Display(Name = "ФИО")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Введите корректный номер телефона")]
        [Display(Name = "Номер телефона")]
        public string? PhoneNumber { get; set; }

        [StringLength(
            500,
            ErrorMessage = "Описание не должно превышать 500 символов")]
        [Display(Name = "О себе")]
        public string? Bio { get; set; }

        [Display(Name = "Новая фотография")]
        public IFormFile? AvatarFile { get; set; }

        public string? CurrentAvatarPath { get; set; }

        [Display(Name = "Удалить текущую фотографию")]
        public bool RemoveAvatar { get; set; }
    }
}