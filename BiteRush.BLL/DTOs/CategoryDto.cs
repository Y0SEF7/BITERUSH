namespace BiteRush.BLL.DTOs
{
    public class CategoryDto
    {
        public int Id { get; set; }
        public string NameEn { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;

        // Used by the admin Categories page
        public int ProductCount { get; set; }
        public string? ImagePath { get; set; }      // picture of the first product in the category
    }
}
