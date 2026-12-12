using BiteRush.BLL.DTOs;

namespace Food_Delivery_System___BITERUSH.Models
{
    // Everything the Home page needs
    public class HomeViewModel
    {
        public List<CategoryDto> Categories { get; set; } = new List<CategoryDto>();
        public List<ProductDto> BestSellers { get; set; } = new List<ProductDto>();
        public int? SelectedCategoryId { get; set; }
    }
}
