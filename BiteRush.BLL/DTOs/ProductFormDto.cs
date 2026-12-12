using System.ComponentModel.DataAnnotations;

namespace BiteRush.BLL.DTOs
{
    // Add / edit product form (admin)
    public class ProductFormDto
    {
        public int? Id { get; set; }                // null = new product

        [Required(ErrorMessage = "Please enter the English name.")]
        [StringLength(100, ErrorMessage = "Name can't be longer than 100 characters.")]
        public string NameEn { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter the Arabic name.")]
        [StringLength(100, ErrorMessage = "Name can't be longer than 100 characters.")]
        public string NameAr { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Please choose a category.")]
        public int CategoryId { get; set; }

        [Range(0.01, 99999999, ErrorMessage = "Price must be more than 0.")]
        public decimal Price { get; set; }

        [StringLength(500, ErrorMessage = "Description can't be longer than 500 characters.")]
        public string? DescriptionEn { get; set; }

        [StringLength(500, ErrorMessage = "Description can't be longer than 500 characters.")]
        public string? DescriptionAr { get; set; }

        public bool IsAvailable { get; set; } = true;

        // Path of the saved picture, e.g. "/images/products/abc.png" (the PL saves the file)
        public string? ImagePath { get; set; }
    }
}
