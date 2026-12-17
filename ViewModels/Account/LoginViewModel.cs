using System.ComponentModel.DataAnnotations;

namespace HelpDesk.ViewModels.Account;

public class LoginViewModel
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    [Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    [StringLength(2048)]
    public string? ReturnUrl { get; set; }
}
