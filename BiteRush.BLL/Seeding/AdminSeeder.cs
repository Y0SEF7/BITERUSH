using BiteRush.DAL.Entities;
using BiteRush.DAL.Repositories;

namespace BiteRush.BLL.Seeding
{
    // Runs once when the app starts.
    // There is no admin register screen (security), so the only admin is created here.
    // The data comes from User Secrets, and the password is saved hashed (BCrypt).
    public static class AdminSeeder
    {
        public static async Task SeedAsync(IAdminRepository admins, IUnitOfWork unitOfWork, AdminSeedSettings? settings)
        {
            // 1) An admin already exists -> do nothing
            if (await admins.AnyAdminAsync())
                return;

            // 2) No admin data in User Secrets -> do nothing
            if (settings == null || settings.Email == "" || settings.Password == "")
                return;

            // 3) Create the admin
            var admin = new Admin
            {
                FullName = settings.FullName == "" ? "BiteRush" : settings.FullName,
                Email = settings.Email.Trim().ToLower(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(settings.Password)
            };

            await admins.AddAsync(admin);
            await unitOfWork.SaveChangesAsync();
        }
    }
}
