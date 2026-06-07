using Microsoft.AspNetCore.Identity;

namespace OnlineSchedule.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; }
    }
}
