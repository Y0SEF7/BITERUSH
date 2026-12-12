namespace BiteRush.BLL.DTOs
{
    // The customer's cart (Cart page + Checkout summary)
    public class CartDto
    {
        public List<CartItemDto> Items { get; set; } = new List<CartItemDto>();
        public int Count { get; set; }                  // total quantity, e.g. 5 items
        public decimal Subtotal { get; set; }
        public decimal DeliveryFee { get; set; }
        public decimal Total { get; set; }              // Subtotal + DeliveryFee
    }

    public class CartItemDto
    {
        public int ProductId { get; set; }
        public string NameEn { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string? DescriptionEn { get; set; }
        public string? DescriptionAr { get; set; }
        public string? ImagePath { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal { get; set; }          // UnitPrice x Quantity
        public bool IsAvailable { get; set; }
    }
}
