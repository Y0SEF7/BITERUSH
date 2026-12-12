using System.ComponentModel.DataAnnotations;

namespace BiteRush.BLL.DTOs
{
    // The delivery details form on the Checkout page
    public class CheckoutDto
    {
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100, ErrorMessage = "Name can't be longer than 100 characters.")]
        public string DeliveryName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your phone.")]
        [StringLength(20, ErrorMessage = "Phone can't be longer than 20 characters.")]
        public string DeliveryPhone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your street.")]
        [StringLength(150, ErrorMessage = "Street can't be longer than 150 characters.")]
        public string Street { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your area.")]
        [StringLength(100, ErrorMessage = "Area can't be longer than 100 characters.")]
        public string Area { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Can't be longer than 100 characters.")]
        public string? BuildingDetails { get; set; }

        [StringLength(300, ErrorMessage = "Notes can't be longer than 300 characters.")]
        public string? Notes { get; set; }
    }
}
