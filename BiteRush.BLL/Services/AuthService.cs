using BiteRush.BLL.DTOs;
using BiteRush.DAL.Entities;
using BiteRush.DAL.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BiteRush.BLL.Services
{
    public interface IAuthService
    {
        Task<string?> RegisterAsync(RegisterDto dto);              // null = success, otherwise the error message
        Task<LoggedInUserDto?> LoginAsync(LoginDto dto);           // null = wrong email or password
        Task<string?> DeleteAccountAsync(int customerId);          // null = success, otherwise the error message
        Task<bool> IsAccountActiveAsync(int id, string role);      // checked on every request (old login cookies)
    }

    public class AuthService : IAuthService
    {
        private readonly IAdminRepository _admins;
        private readonly ICustomerRepository _customers;
        private readonly IOrderRepository _orders;
        private readonly ICartRepository _cart;
        private readonly IUnitOfWork _unitOfWork;

        public AuthService(IAdminRepository admins, ICustomerRepository customers,
                           IOrderRepository orders, ICartRepository cart, IUnitOfWork unitOfWork)
        {
            _admins = admins;
            _customers = customers;
            _orders = orders;
            _cart = cart;
            _unitOfWork = unitOfWork;
        }

        public async Task<string?> RegisterAsync(RegisterDto dto)
        {
            string email = dto.Email.Trim().ToLower();

            // The email must not be used by another customer or by the admin
            if (await _customers.EmailExistsAsync(email) || await _admins.GetByEmailAsync(email) != null)
                return "This email is already registered.";

            var customer = new Customer
            {
                FullName = dto.FullName.Trim(),
                Email = email,
                Phone = dto.Phone.Trim(),
                Street = dto.Street.Trim(),
                Area = dto.Area.Trim(),
                BuildingDetails = dto.BuildingDetails?.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                CreatedAt = DateTime.Now,
                IsDeleted = false
            };

            await _customers.AddAsync(customer);

            try
            {
                await _unitOfWork.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateException)
            {
                // "Create account" clicked twice -> the unique email index refuses the second one
                return "This email is already registered.";
            }
        }

        public async Task<LoggedInUserDto?> LoginAsync(LoginDto dto)
        {
            string email = dto.Email.Trim().ToLower();

            // 1) Is it the admin?
            var admin = await _admins.GetByEmailAsync(email);
            if (admin != null)
            {
                if (!BCrypt.Net.BCrypt.Verify(dto.Password, admin.PasswordHash))
                    return null;

                return new LoggedInUserDto { Id = admin.AdminId, FullName = admin.FullName, Email = admin.Email, Role = Roles.Admin };
            }

            // 2) Is it a customer? (deleted accounts can't log in)
            var customer = await _customers.GetActiveByEmailAsync(email);
            if (customer != null)
            {
                if (!BCrypt.Net.BCrypt.Verify(dto.Password, customer.PasswordHash))
                    return null;

                return new LoggedInUserDto { Id = customer.CustomerId, FullName = customer.FullName, Email = customer.Email, Role = Roles.Customer };
            }

            // 3) Email not found
            return null;
        }

        // The admin must still exist, the customer must exist and not be deleted
        public async Task<bool> IsAccountActiveAsync(int id, string role)
        {
            if (role == Roles.Admin)
                return await _admins.GetByIdAsync(id) != null;

            if (role == Roles.Customer)
                return await _customers.IsActiveAsync(id);

            return false;
        }

        public async Task<string?> DeleteAccountAsync(int customerId)
        {
            var customer = await _customers.GetActiveByIdAsync(customerId);
            if (customer == null)
                return "Account not found.";

            // Orders still on the way must finish first
            if (await _orders.HasActiveOrdersAsync(customerId))
                return "You can't delete your account while you have orders in progress.";

            // Soft delete: hide the account, keep its old orders for the admin
            customer.IsDeleted = true;
            customer.DeletedAt = DateTime.Now;
            _customers.Update(customer);

            // Empty the cart
            await _cart.ClearAsync(customerId);

            await _unitOfWork.SaveChangesAsync();
            return null;
        }
    }
}
