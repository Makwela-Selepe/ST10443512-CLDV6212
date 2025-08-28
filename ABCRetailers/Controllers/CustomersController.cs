using ABCRetailers.Models;
using ABCRetailers.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ABCRetailers.Controllers
{
    public class CustomersController : Controller
    {
        private readonly IAzureStorageService _storage;
        private readonly ILogger<CustomersController> _logger;

        public CustomersController(IAzureStorageService storage, ILogger<CustomersController> logger)
        {
            _storage = storage;
            _logger = logger;
        }

        // GET: Customers
        public async Task<IActionResult> Index()
        {
            try
            {
                var customers = await _storage.GetAllEntitiesAsync<Customers>();
                return View(customers.OrderByDescending(c => c.Timestamp));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving customers");
                TempData["ErrorMessage"] = "Error retrieving customers. Please try again.";
                return View(new List<Customers>());
            }
        }

        // GET: Customers/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Customers/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Customers customer)
        {
            if (!ModelState.IsValid)
            {
                return View(customer);
            }

            try
            {
                // Check if username already exists
                var existingCustomers = await _storage.GetAllEntitiesAsync<Customers>();
                if (existingCustomers.Any(c => c.Username.Equals(customer.Username, StringComparison.OrdinalIgnoreCase)))
                {
                    ModelState.AddModelError(nameof(customer.Username), "Username already exists.");
                    return View(customer);
                }

                // Check if email already exists
                if (existingCustomers.Any(c => c.Email.Equals(customer.Email, StringComparison.OrdinalIgnoreCase)))
                {
                    ModelState.AddModelError(nameof(customer.Email), "Email already exists.");
                    return View(customer);
                }

                customer.PartitionKey = "CUSTOMER";
                customer.RowKey = Guid.NewGuid().ToString();

                await _storage.InsertEntityAsync(customer);

                _logger.LogInformation("Customer created: {CustomerId}", customer.RowKey);
                TempData["SuccessMessage"] = "Customer created successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating customer");
                ModelState.AddModelError(string.Empty, "Error creating customer. Please try again.");
                return View(customer);
            }
        }

        // GET: Customers/Edit/{id}
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            try
            {
                var customer = await _storage.GetEntityAsync<Customers>("CUSTOMER", id);
                if (customer == null)
                {
                    return NotFound();
                }

                return View(customer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving customer for edit");
                TempData["ErrorMessage"] = "Error retrieving customer.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Customers/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, Customers customer)
        {
            if (id != customer.RowKey)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(customer);
            }

            try
            {
                // Check for duplicate username (excluding current customer)
                var existingCustomers = await _storage.GetAllEntitiesAsync<Customers>();
                if (existingCustomers.Any(c => c.Username.Equals(customer.Username, StringComparison.OrdinalIgnoreCase) && c.RowKey != customer.RowKey))
                {
                    ModelState.AddModelError(nameof(customer.Username), "Username already exists.");
                    return View(customer);
                }

                // Check for duplicate email (excluding current customer)
                if (existingCustomers.Any(c => c.Email.Equals(customer.Email, StringComparison.OrdinalIgnoreCase) && c.RowKey != customer.RowKey))
                {
                    ModelState.AddModelError(nameof(customer.Email), "Email already exists.");
                    return View(customer);
                }

                await _storage.UpdateEntityAsync(customer);

                _logger.LogInformation("Customer updated: {CustomerId}", customer.RowKey);
                TempData["SuccessMessage"] = "Customer updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating customer");
                ModelState.AddModelError(string.Empty, "Error updating customer. Please try again.");
                return View(customer);
            }
        }

        // GET: Customers/Delete/{id}
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            try
            {
                var customer = await _storage.GetEntityAsync<Customers>("CUSTOMER", id);
                if (customer == null)
                {
                    return NotFound();
                }

                // Check if customer has orders
                var orders = await _storage.GetAllEntitiesAsync<Orders>();
                var customerOrders = orders.Where(o => o.CustomerId == customer.RowKey).ToList();

                if (customerOrders.Any())
                {
                    TempData["ErrorMessage"] = $"Cannot delete customer. There are {customerOrders.Count} orders associated with this customer.";
                    return RedirectToAction(nameof(Index));
                }

                return View(customer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving customer for deletion");
                TempData["ErrorMessage"] = "Error retrieving customer.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Customers/Delete/{id}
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
                // Check if customer has orders
                var orders = await _storage.GetAllEntitiesAsync<Orders>();
                var customerOrders = orders.Where(o => o.CustomerId == id).ToList();

                if (customerOrders.Any())
                {
                    TempData["ErrorMessage"] = $"Cannot delete customer. There are {customerOrders.Count} orders associated with this customer.";
                    return RedirectToAction(nameof(Index));
                }

                await _storage.DeleteEntityAsync<Customers>("CUSTOMER", id);

                _logger.LogInformation("Customer deleted: {CustomerId}", id);
                TempData["SuccessMessage"] = "Customer deleted successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting customer");
                TempData["ErrorMessage"] = "Error deleting customer. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Customers/Details/{id}
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            try
            {
                var customer = await _storage.GetEntityAsync<Customers>("CUSTOMER", id);
                if (customer == null)
                {
                    return NotFound();
                }

                // Get customer orders
                var orders = await _storage.GetAllEntitiesAsync<Orders>();
                var customerOrders = orders.Where(o => o.CustomerId == id).ToList();
                ViewBag.OrderCount = customerOrders.Count;

                return View(customer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving customer details");
                TempData["ErrorMessage"] = "Error retrieving customer details.";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}