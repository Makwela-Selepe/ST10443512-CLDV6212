using ABCRetailers.Models;
using ABCRetailers.Models.ViewModels;
using ABCRetailers.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ABCRetailers.Controllers
{
    public class OrdersController : Controller
    {
        private readonly IAzureStorageService _storage;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(IAzureStorageService storage, ILogger<OrdersController> logger)
        {
            _storage = storage;
            _logger = logger;
        }

        // GET: Orders
        public async Task<IActionResult> Index()
        {
            try
            {
                var orders = await _storage.GetAllEntitiesAsync<Orders>();
                if (orders == null)
                {
                    orders = new List<Orders>();
                }

                var orderedOrders = orders.OrderByDescending(o => o.OrderDate).ToList();
                return View(orderedOrders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving orders");
                TempData["ErrorMessage"] = "Error retrieving orders.";
                return View(new List<Orders>());
            }
        }

        // GET: Orders/Create
        public async Task<IActionResult> Create()
        {
            try
            {
                var viewModel = await GetOrderCreateViewModel();
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading order creation page");
                TempData["ErrorMessage"] = "Error loading order creation page.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Orders/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(OrderCreateViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                await PopulateViewModelLists(viewModel);
                return View(viewModel);
            }

            try
            {
                // Validate product exists and has sufficient stock
                var product = await _storage.GetEntityAsync<Products>("Products", viewModel.ProductId);
                if (product == null)
                {
                    ModelState.AddModelError(nameof(viewModel.ProductId), "Selected product does not exist.");
                    await PopulateViewModelLists(viewModel);
                    return View(viewModel);
                }

                if (product.StockAvailable < viewModel.Quantity)
                {
                    ModelState.AddModelError(nameof(viewModel.Quantity), $"Insufficient stock. Only {product.StockAvailable} available.");
                    await PopulateViewModelLists(viewModel);
                    return View(viewModel);
                }

                // Validate customer exists
                var customer = await _storage.GetEntityAsync<Customers>("CUSTOMER", viewModel.CustomerId);
                if (customer == null)
                {
                    ModelState.AddModelError(nameof(viewModel.CustomerId), "Selected customer does not exist.");
                    await PopulateViewModelLists(viewModel);
                    return View(viewModel);
                }

                // Create order entity
                var order = new Orders
                {
                    PartitionKey = "Orders",
                    RowKey = Guid.NewGuid().ToString(),
                    CustomerId = viewModel.CustomerId,
                    CustomerName = $"{customer.Name} {customer.Surname}",
                    ProductId = viewModel.ProductId,
                    ProductName = product.ProductName,
                    Quantity = viewModel.Quantity,
                    TotalPrice = product.Price * viewModel.Quantity,
                    Status = "Pending",
                    ShippingAddress = viewModel.ShippingAddress,
                    OrderDate = DateTimeOffset.UtcNow
                };

                // Update product stock
                product.StockAvailable -= viewModel.Quantity;
                await _storage.UpdateEntityAsync(product);

                await _storage.InsertEntityAsync(order);

                _logger.LogInformation("Order created: {OrderId}", order.OrderId);
                TempData["SuccessMessage"] = $"Order created successfully! Order ID: {order.OrderId}";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating order");
                ModelState.AddModelError(string.Empty, "Error creating order. Please try again.");
                await PopulateViewModelLists(viewModel);
                return View(viewModel);
            }
        }

        // GET: Orders/Edit/{id}
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            try
            {
                var order = await _storage.GetEntityAsync<Orders>("Orders", id);
                if (order == null)
                {
                    return NotFound();
                }

                ViewBag.StatusList = GetStatusSelectList(order.Status);
                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving order for edit");
                TempData["ErrorMessage"] = "Error retrieving order.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Orders/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("RowKey,PartitionKey,ETag,Timestamp,Status,ShippingAddress")] Orders order)
        {
            if (id != order.RowKey)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewBag.StatusList = GetStatusSelectList(order.Status);
                return View(order);
            }

            try
            {
                // Get the existing order to preserve other properties
                var existingOrder = await _storage.GetEntityAsync<Orders>("Orders", id);
                if (existingOrder == null)
                {
                    return NotFound();
                }

                // Update only the allowed fields (Status and ShippingAddress)
                existingOrder.Status = order.Status;
                existingOrder.ShippingAddress = order.ShippingAddress;

                await _storage.UpdateEntityAsync(existingOrder);

                _logger.LogInformation("Order updated: {OrderId}", existingOrder.OrderId);
                TempData["SuccessMessage"] = $"Order {existingOrder.OrderId} updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating order");
                ModelState.AddModelError(string.Empty, "Error updating order. Please try again.");
                ViewBag.StatusList = GetStatusSelectList(order.Status);
                return View(order);
            }
        }

        // GET: Orders/Details/{id}
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            try
            {
                var order = await _storage.GetEntityAsync<Orders>("Orders", id);
                if (order == null)
                {
                    return NotFound();
                }

                // Get customer and product details
                var customer = await _storage.GetEntityAsync<Customers>("CUSTOMER", order.CustomerId);
                var product = await _storage.GetEntityAsync<Products>("Products", order.ProductId);

                ViewBag.Customer = customer;
                ViewBag.Product = product;

                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving order details");
                TempData["ErrorMessage"] = "Error retrieving order details.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Orders/Delete/{id}
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            try
            {
                var order = await _storage.GetEntityAsync<Orders>("Orders", id);
                if (order == null)
                {
                    return NotFound();
                }

                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving order for deletion");
                TempData["ErrorMessage"] = "Error retrieving order.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Orders/Delete/{id}
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            try
            {
                var order = await _storage.GetEntityAsync<Orders>("Orders", id);
                if (order != null)
                {
                    // If order is not delivered, restore product stock
                    if (order.Status != "Delivered")
                    {
                        var product = await _storage.GetEntityAsync<Products>("Products", order.ProductId);
                        if (product != null)
                        {
                            product.StockAvailable += order.Quantity;
                            await _storage.UpdateEntityAsync(product);
                        }
                    }

                    await _storage.DeleteEntityAsync<Orders>("Orders", id);
                }

                _logger.LogInformation("Order deleted: {OrderId}", order?.OrderId);
                TempData["SuccessMessage"] = "Order deleted successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting order");
                TempData["ErrorMessage"] = "Error deleting order. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        // AJAX: Get product details
        [HttpGet]
        public async Task<IActionResult> GetProductDetails(string productId)
        {
            if (string.IsNullOrEmpty(productId))
            {
                return Json(new { success = false });
            }

            try
            {
                var product = await _storage.GetEntityAsync<Products>("Products", productId);
                if (product == null)
                {
                    return Json(new { success = false });
                }

                return Json(new
                {
                    success = true,
                    price = product.Price,
                    stock = product.StockAvailable,
                    description = product.Description,
                    productName = product.ProductName
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting product details");
                return Json(new { success = false });
            }
        }

        private async Task<OrderCreateViewModel> GetOrderCreateViewModel()
        {
            var customers = await _storage.GetAllEntitiesAsync<Customers>();
            var products = await _storage.GetAllEntitiesAsync<Products>();

            var viewModel = new OrderCreateViewModel
            {
                CustomerList = customers?.OrderBy(c => c.Name)
                    .Select(c => new SelectListItem
                    {
                        Value = c.RowKey,
                        Text = $"{c.Name} {c.Surname} - {c.Email}"
                    }).ToList() ?? new List<SelectListItem>(),

                ProductList = products?.Where(p => p.StockAvailable > 0)
                    .OrderBy(p => p.ProductName)
                    .Select(p => new SelectListItem
                    {
                        Value = p.RowKey,
                        Text = $"{p.ProductName} - {p.Price:C} (Stock: {p.StockAvailable})"
                    }).ToList() ?? new List<SelectListItem>()
            };

            return viewModel;
        }

        private async Task PopulateViewModelLists(OrderCreateViewModel viewModel)
        {
            var customers = await _storage.GetAllEntitiesAsync<Customers>();
            var products = await _storage.GetAllEntitiesAsync<Products>();

            viewModel.CustomerList = customers?.OrderBy(c => c.Name)
                .Select(c => new SelectListItem
                {
                    Value = c.RowKey,
                    Text = $"{c.Name} {c.Surname} - {c.Email}",
                    Selected = c.RowKey == viewModel.CustomerId
                }).ToList() ?? new List<SelectListItem>();

            viewModel.ProductList = products?.Where(p => p.StockAvailable > 0)
                .OrderBy(p => p.ProductName)
                .Select(p => new SelectListItem
                {
                    Value = p.RowKey,
                    Text = $"{p.ProductName} - {p.Price:C} (Stock: {p.StockAvailable})",
                    Selected = p.RowKey == viewModel.ProductId
                }).ToList() ?? new List<SelectListItem>();
        }

        private List<SelectListItem> GetStatusSelectList(string currentStatus)
        {
            var statuses = new[] { "Pending", "Processing", "Shipped", "Delivered", "Cancelled" };
            return statuses.Select(s => new SelectListItem
            {
                Value = s,
                Text = s,
                Selected = s == currentStatus
            }).ToList();
        }
    }
}