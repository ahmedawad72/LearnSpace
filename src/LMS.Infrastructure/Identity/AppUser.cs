using Microsoft.AspNetCore.Identity;

namespace LMS.Infrastructure.Identity;

public sealed class AppUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
}
