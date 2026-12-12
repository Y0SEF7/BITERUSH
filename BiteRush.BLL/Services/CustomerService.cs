using BiteRush.BLL.DTOs;
using BiteRush.DAL.Enums;
using BiteRush.DAL.Repositories;

namespace BiteRush.BLL.Services
{
    public interface ICustomerService
    {
        // ---------- Admin "Customers" page ----------
        Task<List<CustomerDto>> GetAllAsync(string? search);

        // ---------- Customer "My Account" page ----------
        Task<AccountDto?> GetAccountAsync(int customerId);
        Task<string?> UpdateAccountAsync(int customerId, AccountDto dto);    // null = success, otherwise the error message
    }

    public class CustomerService : ICustomerService
    {
        private readonly ICustomerRepository _customers;
        private readonly IAdminRepository _admins;
        private readonly IOrderRepository _orders;
        private readonly IUnitOfWork _unitOfWork;

        public CustomerService(ICustomerRepository customers, IAdminRepository admins,
                               IOrderRepository orders, IUnitOfWork unitOfWork)
        {
            _customers = customers;
            _admins = admins;
            _orders = orders;
            _unitOfWork = unitOfWork;
        }

        // ================= Admin =================

        public async Task<List<CustomerDto>> GetAllAsync(string? search)
        {
            var customers = await _customers.GetActiveWithOrdersAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                customers = customers.Where(c =>
                        c.FullName.Contains(search, StringComparison.OrdinalIgnoreCase)
                     || c.Email.Contains(search, StringComparison.OrdinalIgnoreCase)
                     || c.Phone.Contains(search))
                    .ToList();
            }

            return customers.Select(c => new CustomerDto
            {
                Id = c.CustomerId,
                FullName = c.FullName,
                Email = c.Email,
                Phone = c.Phone,
                Address = c.Street + ", " + c.Area,
                CreatedAt = c.CreatedAt,
                OrdersCount = c.Orders.Count,
                ActiveOrders = c.Orders.Count(o => o.Status == OrderStatus.Pending
                                                || o.Status == OrderStatus.Preparing
                                                || o.Status == OrderStatus.OutForDelivery),
                TotalSpent = c.Orders.Where(o => o.Status == OrderStatus.Delivered)
                                     .Sum(o => o.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice) + o.DeliveryFee)
            }).ToList();
        }

        // ================= My Account =================

        public async Task<AccountDto?> GetAccountAsync(int customerId)
        {
            var c = await _customers.GetActiveByIdAsync(customerId);
            if (c == null)
                return null;

            var orders = await _orders.GetByCustomerAsync(customerId);

            return new AccountDto
            {
                FullName = c.FullName,
                Phone = c.Phone,
                Email = c.Email,
                Street = c.Street,
                Area = c.Area,
                BuildingDetails = c.BuildingDetails,
                CreatedAt = c.CreatedAt,
                OrdersCount = orders.Count,
                DeliveredCount = orders.Count(o => o.Status == OrderStatus.Delivered),
                ActiveCount = orders.Count(o => o.Status == OrderStatus.Pending
                                             || o.Status == OrderStatus.Preparing
                                             || o.Status == OrderStatus.OutForDelivery)
            };
        }

        public async Task<string?> UpdateAccountAsync(int customerId, AccountDto dto)
        {
            var customer = await _customers.GetActiveByIdAsync(customerId);
            if (customer == null)
                return "Account not found.";

            // The new email must not be used by another customer or by the admin
            string email = dto.Email.Trim().ToLower();
            var sameEmail = await _customers.GetActiveByEmailAsync(email);
            if ((sameEmail != null && sameEmail.CustomerId != customerId) || await _admins.GetByEmailAsync(email) != null)
                return "This email is already registered.";

            // Change the password only if a new one was typed
            if (!string.IsNullOrEmpty(dto.NewPassword))
            {
                if (string.IsNullOrEmpty(dto.CurrentPassword) || !BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, customer.PasswordHash))
                    return "Your current password is wrong.";

                customer.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            }

            customer.FullName = dto.FullName.Trim();
            customer.Phone = dto.Phone.Trim();
            customer.Email = email;
            customer.Street = dto.Street.Trim();
            customer.Area = dto.Area.Trim();
            customer.BuildingDetails = dto.BuildingDetails?.Trim();

            _customers.Update(customer);
            await _unitOfWork.SaveChangesAsync();
            return null;
        }
    }
}
