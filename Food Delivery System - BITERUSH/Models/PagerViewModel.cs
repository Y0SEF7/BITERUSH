namespace Food_Delivery_System___BITERUSH.Models
{
    // The page buttons under an admin table:  <  1  2  3  >
    public class PagerViewModel
    {
        public int Page { get; set; }
        public int TotalPages { get; set; }

        // The other values to keep in the link (status, search, ...)
        public Dictionary<string, string?> RouteValues { get; set; } = new Dictionary<string, string?>();

        // Route values for the link to page "p"
        public Dictionary<string, string> For(int p)
        {
            var values = RouteValues.Where(v => !string.IsNullOrEmpty(v.Value))
                                    .ToDictionary(v => v.Key, v => v.Value!);
            values["page"] = p.ToString();
            return values;
        }
    }
}
