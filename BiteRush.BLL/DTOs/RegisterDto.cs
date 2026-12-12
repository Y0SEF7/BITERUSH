using System.ComponentModel.DataAnnotations;

namespace BiteRush.BLL.DTOs
{
    // Data the customer types in the Register form
    public class RegisterDto
    {
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100, ErrorMessage = "Name can't be longer than 100 characters.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your email.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email.")]
        [StringLength(100, ErrorMessage = "Email can't be longer than 100 characters.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your phone.")]
        [StringLength(20, ErrorMessage = "Phone can't be longer than 20 characters.")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your street.")]
        [StringLength(150, ErrorMessage = "Street can't be longer than 150 characters.")]
        public string Street { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your area.")]
        [StringLength(100, ErrorMessage = "Area can't be longer than 100 characters.")]
        public string Area { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Can't be longer than 100 characters.")]
        public string? BuildingDetails { get; set; }

        [Required(ErrorMessage = "Please enter a password.")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm your password.")]
        [Compare("Password", ErrorMessage = "Passwords don't match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        // The "I agree to the terms & privacy policy" checkbox must be checked
        [Range(typeof(bool), "true", "true", ErrorMessage = "You must agree to the terms & privacy policy.")]
        public bool AcceptTerms { get; set; }
    }
}
