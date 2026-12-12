using BiteRush.BLL.DTOs;

namespace Food_Delivery_System___BITERUSH.Models
{
    // Everything the Menu page needs
    public class MenuViewModel
    {
        public List<CategoryDto> Categories { get; set; } = new List<CategoryDto>();
        public List<ProductDto> Products { get; set; } = new List<ProductDto>();
        public int? SelectedCategoryId { get; set; }
        public string? Search { get; set; }
        public string? Sort { get; set; }                                          // popular / price-low / price-high
        public Dictionary<int, int> CartQuantities { get; set; } = new Dictionary<int, int>();   // ProductId -> how many in the cart
        public CartDto? Cart { get; set; }                                         // the yellow bar at the bottom (customers only)
    }
}
