namespace BiteRush.BLL.DTOs
{
    // One page of a list (admin tables): the rows of this page + numbers for the pager
    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new List<T>();
        public int TotalCount { get; set; }        // rows after the search / filter (all pages)
        public int Page { get; set; }
        public int TotalPages { get; set; }

        // Page number -> always between 1 and the last page
        public static int ClampPage(int page, int totalCount, int pageSize, out int totalPages)
        {
            totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            return Math.Clamp(page, 1, totalPages);
        }
    }
}
