using BiteRush.BLL.DTOs;
using BiteRush.DAL.Entities;
using BiteRush.DAL.Enums;
using BiteRush.DAL.Repositories;

namespace BiteRush.BLL.Services
{
    public interface IOrderService
    {
        // ---------- Customer ----------
        Task<CheckoutDto> GetCheckoutFormAsync(int customerId);                    // filled with the saved address
        Task<(int? OrderId, string? Error)> PlaceOrderAsync(int customerId, CheckoutDto dto);
        Task<List<OrderDto>> GetCustomerOrdersAsync(int customerId);               // newest first
        Task<OrderDto?> GetCustomerOrderAsync(int customerId, int orderId);        // null = not his order

        // ---------- Admin ----------
        Task<List<OrderDto>> GetAllAsync(string? status, string? search);          // newest first
        Task<Dictionary<string, int>> CountByStatusAsync();                        // the numbers on the filter pills
        Task<OrderDto?> GetAsync(int orderId);
        Task<string?> UpdateStatusAsync(int orderId, string status);               // null = success, otherwise the error message
        Task<string?> MarkDeliveredAsync(int orderId);                             // Delivered = the cash was collected
    }

    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orders;
        private readonly IInvoiceRepository _invoices;
        private readonly ICartRepository _cart;
        private readonly ICustomerRepository _customers;
        private readonly IUnitOfWork _unitOfWork;

        public OrderService(IOrderRepository orders, IInvoiceRepository invoices, ICartRepository cart,
                            ICustomerRepository customers, IUnitOfWork unitOfWork)
        {
            _orders = orders;
            _invoices = invoices;
            _cart = cart;
            _customers = customers;
            _unitOfWork = unitOfWork;
        }

        // ================= Customer =================

        public async Task<CheckoutDto> GetCheckoutFormAsync(int customerId)
        {
            var customer = await _customers.GetActiveByIdAsync(customerId);
            if (customer == null)
                return new CheckoutDto();

            return new CheckoutDto
            {
                DeliveryName = customer.FullName,
                DeliveryPhone = customer.Phone,
                Street = customer.Street,
                Area = customer.Area,
                BuildingDetails = customer.BuildingDetails
            };
        }

        // Cart -> Order + OrderItems + Invoice, then empty the cart.
        // Everything runs in ONE transaction: if any step fails nothing is saved.
        public async Task<(int? OrderId, string? Error)> PlaceOrderAsync(int customerId, CheckoutDto dto)
        {
            var cartItems = await _cart.GetCustomerCartAsync(customerId);
            if (cartItems.Count == 0)
                return (null, "Your cart is empty.");

            var unavailable = cartItems.FirstOrDefault(ci => !ci.Product.IsAvailable);
            if (unavailable != null)
                return (null, $"\"{unavailable.Product.NameEn}\" is not available now. Please remove it from your cart.");

            await using var transaction = await _unitOfWork.BeginTransactionAsync();

            // 1) The order and its items (UnitPrice = the price right now)
            var order = new Order
            {
                CustomerId = customerId,
                OrderDate = DateTime.Now,
                Status = OrderStatus.Pending,
                DeliveryName = dto.DeliveryName.Trim(),
                DeliveryPhone = dto.DeliveryPhone.Trim(),
                Street = dto.Street.Trim(),
                Area = dto.Area.Trim(),
                BuildingDetails = dto.BuildingDetails?.Trim(),
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                DeliveryFee = CartService.DeliveryFee
            };

            foreach (var ci in cartItems)
            {
                order.OrderItems.Add(new OrderItem
                {
                    ProductId = ci.ProductId,
                    Quantity = ci.Quantity,
                    UnitPrice = ci.Product.Price
                });
            }

            await _orders.AddAsync(order);
            await _unitOfWork.SaveChangesAsync();          // now order.OrderId has a value

            // 2) The invoice: INV-<OrderId>
            await _invoices.AddAsync(new Invoice
            {
                OrderId = order.OrderId,
                InvoiceNumber = "INV-" + order.OrderId.ToString("0000"),
                IssueDate = DateTime.Now
            });

            // 3) Empty the cart
            await _cart.ClearAsync(customerId);

            await _unitOfWork.SaveChangesAsync();
            await transaction.CommitAsync();

            return (order.OrderId, null);
        }

        public async Task<List<OrderDto>> GetCustomerOrdersAsync(int customerId)
        {
            var orders = await _orders.GetByCustomerAsync(customerId);
            return orders.Select(ToDto).ToList();
        }

        public async Task<OrderDto?> GetCustomerOrderAsync(int customerId, int orderId)
        {
            var order = await _orders.GetWithDetailsAsync(orderId);
            if (order == null || order.CustomerId != customerId)
                return null;

            return ToDto(order);
        }

        // ================= Admin =================

        public async Task<List<OrderDto>> GetAllAsync(string? status, string? search)
        {
            OrderStatus? filter = null;
            if (Enum.TryParse(status, out OrderStatus parsed) && Enum.IsDefined(parsed))
                filter = parsed;

            var orders = (await _orders.GetAllWithDetailsAsync(filter)).Select(ToDto).ToList();

            // Search by order number, customer name / phone or product name
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().TrimStart('#');
                orders = orders.Where(o =>
                        o.OrderNumber.Contains(search, StringComparison.OrdinalIgnoreCase)
                     || o.InvoiceNumber.Contains(search, StringComparison.OrdinalIgnoreCase)
                     || o.CustomerName.Contains(search, StringComparison.OrdinalIgnoreCase)
                     || o.DeliveryPhone.Contains(search)
                     || o.Items.Any(i => i.NameEn.Contains(search, StringComparison.OrdinalIgnoreCase) || i.NameAr.Contains(search)))
                    .ToList();
            }

            return orders;
        }

        public async Task<Dictionary<string, int>> CountByStatusAsync()
        {
            var counts = new Dictionary<string, int>();
            foreach (OrderStatus s in Enum.GetValues<OrderStatus>())
                counts[s.ToString()] = await _orders.CountByStatusAsync(s);

            return counts;
        }

        public async Task<OrderDto?> GetAsync(int orderId)
        {
            var order = await _orders.GetWithDetailsAsync(orderId);
            return order == null ? null : ToDto(order);
        }

        // Pending -> Preparing -> Out for delivery, or Cancelled.
        // "Delivered" is set only by MarkDeliveredAsync (it means the cash was collected).
        public async Task<string?> UpdateStatusAsync(int orderId, string status)
        {
            var order = await _orders.GetByIdAsync(orderId);
            if (order == null)
                return "Order not found.";

            if (!Enum.TryParse(status, out OrderStatus newStatus) || !Enum.IsDefined(newStatus))
                return "Please choose a status.";

            if (order.Status == OrderStatus.Delivered || order.Status == OrderStatus.Cancelled)
                return "This order is finished, its status can't be changed.";

            if (newStatus == OrderStatus.Delivered)
                return "Use \"Mark delivered & paid\" when the cash is collected.";

            order.Status = newStatus;
            _orders.Update(order);
            await _unitOfWork.SaveChangesAsync();
            return null;
        }

        public async Task<string?> MarkDeliveredAsync(int orderId)
        {
            var order = await _orders.GetByIdAsync(orderId);
            if (order == null)
                return "Order not found.";

            if (order.Status == OrderStatus.Delivered || order.Status == OrderStatus.Cancelled)
                return "This order is finished, its status can't be changed.";

            order.Status = OrderStatus.Delivered;
            order.DeliveredAt = DateTime.Now;      // the DB check: Delivered <-> DeliveredAt is filled
            _orders.Update(order);
            await _unitOfWork.SaveChangesAsync();
            return null;
        }

        // ================= Helpers =================

        // Entity -> DTO (with totals)
        public static OrderDto ToDto(Order o)
        {
            var dto = new OrderDto
            {
                Id = o.OrderId,
                OrderNumber = "ORD-" + o.OrderId.ToString("0000"),
                InvoiceNumber = o.Invoice?.InvoiceNumber ?? "INV-" + o.OrderId.ToString("0000"),
                OrderDate = o.OrderDate,
                DeliveredAt = o.DeliveredAt,
                Status = o.Status.ToString(),
                PaymentStatus = o.Status == OrderStatus.Delivered ? "Paid"
                              : o.Status == OrderStatus.Cancelled ? "None"
                              : "Unpaid",
                CustomerId = o.CustomerId,
                CustomerName = o.Customer?.FullName ?? o.DeliveryName,
                CustomerEmail = o.Customer?.Email ?? "",
                DeliveryName = o.DeliveryName,
                DeliveryPhone = o.DeliveryPhone,
                Street = o.Street,
                Area = o.Area,
                BuildingDetails = o.BuildingDetails,
                Notes = o.Notes,
                DeliveryFee = o.DeliveryFee,
                Items = o.OrderItems.Select(oi => new OrderItemDto
                {
                    ProductId = oi.ProductId,
                    NameEn = oi.Product?.NameEn ?? "",
                    NameAr = oi.Product?.NameAr ?? "",
                    ImagePath = oi.Product?.ImagePath,
                    Quantity = oi.Quantity,
                    UnitPrice = oi.UnitPrice,
                    LineTotal = oi.UnitPrice * oi.Quantity
                }).ToList()
            };

            dto.ItemsCount = dto.Items.Sum(i => i.Quantity);
            dto.Subtotal = dto.Items.Sum(i => i.LineTotal);
            dto.Total = dto.Subtotal + dto.DeliveryFee;
            return dto;
        }
    }
}
