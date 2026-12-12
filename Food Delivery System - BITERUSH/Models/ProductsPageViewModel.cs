using BiteRush.BLL.DTOs;

namespace Food_Delivery_System___BITERUSH.Models
{
    // Everything the admin Products page needs
    public class ProductsPageViewModel
    {
        public List<CategoryDto> Categories { get; set; } = new List<CategoryDto>();
        public Dictionary<int, int> CountByCategory { get; set; } = new Dictionary<int, int>();   // for the filter buttons
        public int AllCount { get; set; }

        public List<ProductDto> Products { get; set; } = new List<ProductDto>();   // the current page only
        public int FilteredCount { get; set; }
        public int? SelectedCategoryId { get; set; }
        public string? Search { get; set; }

        public int Page { get; set; }
        public int TotalPages { get; set; }
    }
}
