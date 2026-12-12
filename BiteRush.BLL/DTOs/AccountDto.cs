using System.ComponentModel.DataAnnotations;

namespace BiteRush.BLL.DTOs
{
    // The "My Account" form (customer)
    public class AccountDto
    {
        // ---------- 1) Personal info ----------
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100, ErrorMessage = "Name can't be longer than 100 characters.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your phone.")]
        [StringLength(20, ErrorMessage = "Phone can't be longer than 20 characters.")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your email.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email.")]
        [StringLength(100, ErrorMessage = "Email can't be longer than 100 characters.")]
        public string Email { get; set; } = string.Empty;

        // ---------- 2) Delivery address ----------
        [Required(ErrorMessage = "Please enter your street.")]
        [StringLength(150, ErrorMessage = "Street can't be longer than 150 characters.")]
        public string Street { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your area.")]
        [StringLength(100, ErrorMessage = "Area can't be longer than 100 characters.")]
        public string Area { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Can't be longer than 100 characters.")]
        public string? BuildingDetails { get; set; }

        // ---------- 3) Change password (all empty = keep the old password) ----------
        public string? CurrentPassword { get; set; }

        [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
        public string? NewPassword { get; set; }

        [Compare("NewPassword", ErrorMessage = "Passwords don't match.")]
        public string? ConfirmNewPassword { get; set; }

        // ---------- Shown on the left card (not edited) ----------
        public DateTime CreatedAt { get; set; }
        public int OrdersCount { get; set; }
        public int DeliveredCount { get; set; }
        public int ActiveCount { get; set; }
    }
}
