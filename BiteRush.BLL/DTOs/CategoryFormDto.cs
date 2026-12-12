using System.ComponentModel.DataAnnotations;

namespace BiteRush.BLL.DTOs
{
    // Add / edit category form (admin)
    public class CategoryFormDto
    {
        public int? Id { get; set; }                // null = new category

        [Required(ErrorMessage = "Please enter the English name.")]
        [StringLength(50, ErrorMessage = "Name can't be longer than 50 characters.")]
        public string NameEn { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter the Arabic name.")]
        [StringLength(50, ErrorMessage = "Name can't be longer than 50 characters.")]
        public string NameAr { get; set; } = string.Empty;
    }
}
