using System.Data.Common;
using BiteRush.BLL.DTOs;
using BiteRush.DAL.Entities;
using BiteRush.DAL.Enums;
using BiteRush.DAL.Repositories;
using Microsoft.EntityFrameworkCore;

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
        Task<PagedResult<OrderDto>> GetPageAsync(string? status, string? search, int page, int pageSize);   // newest first, filter + paging in SQL
        Task<Dictionary<string, int>> CountByStatusAsync();                        // the numbers on the filter pills
        Task<(decimal Paid, decimal Unpaid)> GetPaymentTotalsAsync(string? search); // Invoices page boxes
        Task<OrderDto?> GetAsync(int orderId);
        Task<string?> UpdateStatusAsync(int orderId, string status);               // null = success, otherwise the error message
        Task<string?> MarkDeliveredAsync(int orderId);                             // Delivered = the cash was collected
    }

    public class OrderService : IOrderService
    {
        // The status changes allowed in the normal status list (always forward, never back):
        //   Pending        -> Preparing or Cancelled
        //   Preparing      -> OutForDelivery or Cancelled
        //   OutForDelivery -> Cancelled
        //   Delivered / Cancelled -> nothing (the order is finished)
        // OutForDelivery -> Delivered is NOT here: Delivered means "the cash was collected",
        // so it is set only by MarkDeliveredAsync (the "Mark delivered & paid" button).
        public static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedNext = new Dictionary<OrderStatus, OrderStatus[]>
        {
            [OrderStatus.Pending] = new[] { OrderStatus.Preparing, OrderStatus.Cancelled },
            [OrderStatus.Preparing] = new[] { OrderStatus.OutForDelivery, OrderStatus.Cancelled },
            [OrderStatus.OutForDelivery] = new[] { OrderStatus.Cancelled },
            [OrderStatus.Delivered] = new OrderStatus[0],
            [OrderStatus.Cancelled] = new OrderStatus[0]
        };

        private readonly IOrderRepository _orders;
        private readonly IInvoiceRepository _invoices;
        private readonly ICartRepository _cart;
        private readonly ICustomerRepository _customers;
        private readonly IProductRepository _products;
        private readonly IUnitOfWork _unitOfWork;

        public OrderService(IOrderRepository orders, IInvoiceRepository invoices, ICartRepository cart,
                            ICustomerRepository customers, IProductRepository products, IUnitOfWork unitOfWork)
        {
            _orders = orders;
            _invoices = invoices;
            _cart = cart;
            _customers = customers;
            _products = products;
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
        // Everything runs in ONE transaction: if any step fails (or we stop) nothing is saved.
        public async Task<(int? OrderId, string? Error)> PlaceOrderAsync(int customerId, CheckoutDto dto)
        {
            // A deleted account can't order
            if (!await _customers.IsActiveAsync(customerId))
                return (null, "Your account is not active.");

            // "return" before Commit -> the transaction is rolled back when it is disposed
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                // 1) Read the cart INSIDE the transaction -> the newest prices and availability
                var cartItems = await _cart.GetCustomerCartAsync(customerId);
                if (cartItems.Count == 0)
                    return (null, "Your cart is empty.");

                var unavailable = cartItems.FirstOrDefault(ci => !ci.Product.IsAvailable);
                if (unavailable != null)
                    return (null, $"\"{unavailable.Product.NameEn}\" is not available now. Please remove it from your cart.");

                // 2) Lock the products until the order is saved, and check the price / availability didn't change
                //    after we read them. The default level (Read Committed) doesn't keep what we read fixed,
                //    so the lock does it: the admin's price change or "not available" waits until we finish.
                //    (Sorted by ProductId: two checkouts always lock in the same order -> they can't block each other)
                foreach (var ci in cartItems.OrderBy(ci => ci.ProductId))
                {
                    if (!await _products.LockIfUnchangedAsync(ci.ProductId, ci.Product.Price))
                        return (null, $"The price or availability of \"{ci.Product.NameEn}\" just changed. Please check your cart and try again.");
                }

                // 3) Take the items out of the cart: delete exactly the rows we read (same product + same quantity).
                //    - "Place order" clicked twice: the second click waits (at the lock above) until the first one is saved,
                //      then finds nothing to delete -> it stops, so only ONE order is created.
                //    - A quantity changed after we read the cart -> that row is not deleted -> we stop.
                //    - A product added after we read the cart is not touched -> it stays in the cart.
                int taken = 0;
                foreach (var ci in cartItems)
                    taken += await _cart.DeleteItemAsync(customerId, ci.ProductId, onlyIfQuantity: ci.Quantity);

                if (taken != cartItems.Count)
                    return (null, "Your cart changed while placing the order. Please check it and try again.");

                // 4) The order and its items (UnitPrice = the price we checked and locked)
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

                // 5) The invoice: INV-<OrderId>
                await _invoices.AddAsync(new Invoice
                {
                    OrderId = order.OrderId,
                    InvoiceNumber = "INV-" + order.OrderId.ToString("0000"),
                    IssueDate = DateTime.Now
                });

                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return (order.OrderId, null);
            }
            catch (Exception ex) when (ex is DbUpdateException || ex is DbException)
            {
                // Nothing was saved: the transaction is rolled back when it is disposed without Commit
                return (null, "Your order couldn't be placed. Please try again.");
            }
        }

        public async Task<List<OrderDto>> GetCustomerOrdersAsync(int customerId)
        {
            if (!await _customers.IsActiveAsync(customerId))
                return new List<OrderDto>();

            var orders = await _orders.GetByCustomerAsync(customerId);
            return orders.Select(ToDto).ToList();
        }

        public async Task<OrderDto?> GetCustomerOrderAsync(int customerId, int orderId)
        {
            if (!await _customers.IsActiveAsync(customerId))
                return null;

            var order = await _orders.GetWithDetailsAsync(orderId);
            if (order == null || order.CustomerId != customerId)
                return null;

            return ToDto(order);
        }

        // ================= Admin =================

        public async Task<PagedResult<OrderDto>> GetPageAsync(string? status, string? search, int page, int pageSize)
        {
            OrderStatus? filter = null;
            if (Enum.TryParse(status, out OrderStatus parsed) && Enum.IsDefined(parsed))
                filter = parsed;

            search = search?.Trim();

            int total = await _orders.CountAsync(filter, search);
            page = PagedResult<OrderDto>.ClampPage(page, total, pageSize, out int totalPages);

            var orders = await _orders.GetPageAsync(filter, search, (page - 1) * pageSize, pageSize);

            return new PagedResult<OrderDto>
            {
                Items = orders.Select(ToDto).ToList(),
                TotalCount = total,
                Page = page,
                TotalPages = totalPages
            };
        }

        public async Task<Dictionary<string, int>> CountByStatusAsync()
        {
            var counts = await _orders.CountByStatusAsync();      // one GROUP BY query

            // Every status is in the result, even with 0 orders
            return Enum.GetValues<OrderStatus>().ToDictionary(s => s.ToString(), s => counts.GetValueOrDefault(s));
        }

        public async Task<(decimal Paid, decimal Unpaid)> GetPaymentTotalsAsync(string? search)
        {
            search = search?.Trim();
            decimal paid = await _orders.SumTotalAsync(delivered: true, search);
            decimal unpaid = await _orders.SumTotalAsync(delivered: false, search);
            return (paid, unpaid);
        }

        public async Task<OrderDto?> GetAsync(int orderId)
        {
            var order = await _orders.GetWithDetailsAsync(orderId);
            return order == null ? null : ToDto(order);
        }

        // Only the changes in AllowedNext are accepted (no going back, nothing after Delivered / Cancelled)
        public async Task<string?> UpdateStatusAsync(int orderId, string status)
        {
            var order = await _orders.GetByIdAsync(orderId);
            if (order == null)
                return "Order not found.";

            if (!Enum.TryParse(status, out OrderStatus newStatus) || !Enum.IsDefined(newStatus))
                return "Please choose a status.";

            if (newStatus == order.Status)
                return null;                                     // nothing changed

            if (order.Status == OrderStatus.Delivered || order.Status == OrderStatus.Cancelled)
                return "This order is finished, its status can't be changed.";

            // Delivered = paid -> only with the "Mark delivered & paid" button
            if (newStatus == OrderStatus.Delivered)
                return "Use \"Mark delivered & paid\" after the customer pays.";

            if (!AllowedNext[order.Status].Contains(newStatus))
                return $"An order can't go from {order.Status} to {newStatus}.";

            order.Status = newStatus;
            _orders.Update(order);
            return await SaveAsync();
        }

        // "Mark delivered & paid" button: the ONLY way to Delivered (Cash on Delivery: delivered = the cash was collected)
        public async Task<string?> MarkDeliveredAsync(int orderId)
        {
            var order = await _orders.GetByIdAsync(orderId);
            if (order == null)
                return "Order not found.";

            if (order.Status != OrderStatus.OutForDelivery)
                return "Only an order that is out for delivery can be marked as delivered & paid.";

            order.Status = OrderStatus.Delivered;
            order.DeliveredAt = DateTime.Now;                    // the DB check: Delivered <-> DeliveredAt is filled
            _orders.Update(order);
            return await SaveAsync();
        }

        // SaveChanges -> null, or a message if the database refused the change
        private async Task<string?> SaveAsync()
        {
            try
            {
                await _unitOfWork.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateException)
            {
                return "The order couldn't be updated. Please try again.";
            }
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
                // Like the ERD: Paid only when Delivered, otherwise Unpaid (cancelled orders too)
                PaymentStatus = o.Status == OrderStatus.Delivered ? "Paid" : "Unpaid",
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

            dto.NextStatuses = AllowedNext[o.Status].Select(s => s.ToString()).ToList();
            dto.CanMarkDelivered = o.Status == OrderStatus.OutForDelivery;
            dto.ItemsCount = dto.Items.Sum(i => i.Quantity);
            dto.Subtotal = dto.Items.Sum(i => i.LineTotal);
            dto.Total = dto.Subtotal + dto.DeliveryFee;
            return dto;
        }
    }
}
