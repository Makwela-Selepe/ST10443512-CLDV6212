using ABCRetailers.Models;
using ABCRetailers.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ABCRetailers.Controllers
{
    public class ProductsController : Controller
    {
        private readonly IAzureStorageService _storageService;
        private readonly Random _random;

        public ProductsController(IAzureStorageService storageService)
        {
            _storageService = storageService;
            _random = new Random();
        }

        // GET: Products
        public async Task<IActionResult> Index()
        {
            try
            {
                var products = await _storageService.GetAllEntitiesAsync<Products>();
                var orderedProducts = products.OrderByDescending(p => p.Timestamp).ToList();
                return View(orderedProducts);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error retrieving products.";
                return View(new System.Collections.Generic.List<Products>());
            }
        }

        // GET: Products/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Products product, IFormFile? ImageFile)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Upload image if provided
                    if (ImageFile != null && ImageFile.Length > 0)
                    {
                        product.ImageUrl = await _storageService.UploadImageAsync(ImageFile, "product-images");
                    }

                    // Assign random price if not set
                    if (product.Price <= 0)
                    {
                        product.Price = (decimal)Math.Round(_random.NextDouble() * 1000, 2);
                    }

                    // Generate IDs
                    product.PartitionKey = "Products";
                    product.RowKey = Guid.NewGuid().ToString();

                    await _storageService.InsertEntityAsync(product);
                    TempData["SuccessMessage"] = "Product created successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, "Error creating product. Please try again.");
                }
            }

            return View(product);
        }

        // GET: Products/Edit/{id}
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                TempData["ErrorMessage"] = "Product ID is required.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var product = await _storageService.GetEntityAsync<Products>("Products", id);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                return View(product);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error retrieving product.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Products/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, Products product, IFormFile? ImageFile)
        {
            if (id != product.RowKey)
            {
                TempData["ErrorMessage"] = "Product ID mismatch.";
                return RedirectToAction(nameof(Index));
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Get the existing product to preserve the image URL if no new image is uploaded
                    var existingProduct = await _storageService.GetEntityAsync<Products>("Products", id);
                    if (existingProduct == null)
                    {
                        TempData["ErrorMessage"] = "Product not found.";
                        return RedirectToAction(nameof(Index));
                    }

                    // Upload new image if provided
                    if (ImageFile != null && ImageFile.Length > 0)
                    {
                        // Delete old image if exists
                        if (!string.IsNullOrEmpty(existingProduct.ImageUrl))
                        {
                            var oldFileName = System.IO.Path.GetFileName(existingProduct.ImageUrl);
                            await _storageService.DeleteBlobAsync(oldFileName, "product-images");
                        }

                        product.ImageUrl = await _storageService.UploadImageAsync(ImageFile, "product-images");
                    }
                    else
                    {
                        // Keep the existing image
                        product.ImageUrl = existingProduct.ImageUrl;
                    }

                    // Preserve other properties that shouldn't change
                    product.PartitionKey = existingProduct.PartitionKey;
                    product.Timestamp = existingProduct.Timestamp;

                    await _storageService.UpdateEntityAsync(product);
                    TempData["SuccessMessage"] = "Product updated successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, "Error updating product. Please try again.");
                }
            }

            return View(product);
        }

        // GET: Products/Delete/{id}
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            try
            {
                var product = await _storageService.GetEntityAsync<Products>("Products", id);
                if (product == null)
                    return NotFound();

                return View(product);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error retrieving product.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Products/Delete/{id}
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            try
            {
                var product = await _storageService.GetEntityAsync<Products>("Products", id);
                if (product != null)
                {
                    // Delete associated image from blob
                    if (!string.IsNullOrEmpty(product.ImageUrl))
                    {
                        var fileName = System.IO.Path.GetFileName(product.ImageUrl);
                        await _storageService.DeleteBlobAsync(fileName, "product-images");
                    }

                    await _storageService.DeleteEntityAsync<Products>("Products", id);
                    TempData["SuccessMessage"] = "Product deleted successfully.";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error deleting product.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Products/Details/{id}
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            try
            {
                var product = await _storageService.GetEntityAsync<Products>("Products", id);
                if (product == null)
                    return NotFound();

                return View(product);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error retrieving product details.";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}