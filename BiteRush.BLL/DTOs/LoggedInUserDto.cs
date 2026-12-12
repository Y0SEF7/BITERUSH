namespace BiteRush.BLL.DTOs
{
    // Returned after a successful login -> saved in the login cookie
    public class LoggedInUserDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;    // Roles.Admin or Roles.Customer
    }
}
