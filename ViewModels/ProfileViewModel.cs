namespace OnlineSchedule.ViewModels
{
    public class ProfileViewModel
    {
        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string? PhoneNumber { get; set; }

        public string? Bio { get; set; }

        public string? AvatarPath { get; set; }

        public IList<string> Roles { get; set; } = new List<string>();
    }
}