namespace BiteRush.DAL.Entities
{
    public class Product
    {
        public int ProductId { get; set; }

        public int CategoryId { get; set; }

        public string NameEn { get; set; } = string.Empty;

        public string NameAr { get; set; } = string.Empty;

        public string? DescriptionEn { get; set; }

        public string? DescriptionAr { get; set; }

        public decimal Price { get; set; }

        public string? ImagePath { get; set; }

        public bool IsAvailable { get; set; } = true;


        // Navigation Properties
        public Category Category { get; set; } = null!;
        public ICollection<CartItem> CartItems { get; set; }=new List<CartItem>();
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    }
}