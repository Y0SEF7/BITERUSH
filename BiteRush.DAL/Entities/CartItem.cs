namespace BiteRush.DAL.Entities
{
    public class CartItem
    {
        public int CustomerId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public DateTime AddedAt { get; set; }

        // Navigation Properties
        public Product Product { get; set; } = null!;
        public Customer Customer { get; set; } = null!;
    }
}