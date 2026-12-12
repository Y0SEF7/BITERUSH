using BiteRush.BLL.DTOs;

namespace Food_Delivery_System___BITERUSH.Models
{
    // Everything the admin Categories page needs
    public class CategoriesPageViewModel
    {
        public List<CategoryDto> Categories { get; set; } = new List<CategoryDto>();
        public CategoryFormDto Form { get; set; } = new CategoryFormDto();     // the Add / Edit form on the right
        public CategoryDto? ToDelete { get; set; }                             // shows the "Delete?" box
        public string? Search { get; set; }
    }
}
