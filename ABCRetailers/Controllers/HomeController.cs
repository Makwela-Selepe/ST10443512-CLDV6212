using ABCRetailers.Models;
using ABCRetailers.Models.ViewModels;
using ABCRetailers.Services;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetailers.Controllers
{
    public class HomeController : Controller
    {
        private readonly IAzureStorageService _storageService;

        public HomeController(IAzureStorageService storageService)
        {
            _storageService = storageService;
        }

        public async Task<IActionResult> Index()
        {
            // Get all customers, products, and orders
            var customers = await _storageService.GetAllEntitiesAsync<Customers>();
            var products = await _storageService.GetAllEntitiesAsync<Products>();
            var orders = await _storageService.GetAllEntitiesAsync<Orders>();

            // Get featured products (latest 6 by Timestamp)
            var featuredProducts = products
                .OrderByDescending(p => p.Timestamp)
                .Take(6)
                .ToList();

            // Prepare view model
            var viewModel = new HomeViewModel
            {
                CustomersCount = customers.Count,
                ProductsCount = products.Count,
                OrdersCount = orders.Count,
                FeaturedProducts = featuredProducts
            };

            return View(viewModel);
        }

        // ... rest of the HomeController code
    }
}