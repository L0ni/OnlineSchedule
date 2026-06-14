using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace OnlineSchedule.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(150)]
        [Display(Name = "ФИО")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "О себе")]
        public string? Bio { get; set; }

        [StringLength(260)]
        public string? AvatarPath { get; set; }

        [Display(Name = "Группа")]
        public int? GroupId { get; set; }

        public Group? Group { get; set; }

        [Display(Name = "Преподаватель")]
        public int? TeacherId { get; set; }

        public Teacher? Teacher { get; set; }
    }
}