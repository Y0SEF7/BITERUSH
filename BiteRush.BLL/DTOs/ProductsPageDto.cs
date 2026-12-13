namespace BiteRush.BLL.DTOs
{
    // Admin Products page: one page of products + the numbers on the category buttons
    public class ProductsPageDto : PagedResult<ProductDto>
    {
        public Dictionary<int, int> CountByCategory { get; set; } = new Dictionary<int, int>();   // CategoryId -> products
        public int AllCount { get; set; }
    }
}
