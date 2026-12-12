using System.ComponentModel.DataAnnotations;

namespace BiteRush.BLL.DTOs
{
    // Data typed in the Login form (admin and customer use the same form)
    public class LoginDto
    {
        [Required(ErrorMessage = "Please enter your email.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your password.")]
        public string Password { get; set; } = string.Empty;

        // true -> the login cookie stays after closing the browser
        public bool RememberMe { get; set; }
    }
}
