namespace BiteRush.DAL.Entities
{
    public class Invoice
    {
        public int InvoiceId { get; set; }
        public int OrderId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime IssueDate { get; set; }

        //Navigation Properties
        public Order Order { get; set; } = null!;
    }
}