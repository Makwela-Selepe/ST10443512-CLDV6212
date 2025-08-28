using ABCRetailers.Models;
using ABCRetailers.Services;
using Microsoft.AspNetCore.Mvc;
using System;
using System.IO;
using System.Threading.Tasks;

namespace ABCRetailers.Controllers
{
    public class UploadController : Controller
    {
        private readonly IAzureStorageService _storageService;
        private readonly ILogger<UploadController> _logger;

        public UploadController(IAzureStorageService storageService, ILogger<UploadController> logger)
        {
            _storageService = storageService;
            _logger = logger;
        }

        // GET: /Upload
        // GET: /Upload/Index
        [HttpGet]
        public IActionResult Index()
        {
            return View(new FileUploadModel());
        }

        // POST: /Upload
        // POST: /Upload/Index
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(FileUploadModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.ProofOfPayment == null || model.ProofOfPayment.Length == 0)
            {
                ModelState.AddModelError(string.Empty, "Please select a file to upload.");
                return View(model);
            }

            try
            {
                // Validate file size (10MB max)
                if (model.ProofOfPayment.Length > 10 * 1024 * 1024)
                {
                    ModelState.AddModelError(string.Empty, "File size must be less than 10MB.");
                    return View(model);
                }

                // Upload file using the storage service
                var fileName = await _storageService.UploadFileAsync(model.ProofOfPayment, "payment-proofs");

                _logger.LogInformation("File uploaded successfully: {FileName}", fileName);

                TempData["SuccessMessage"] = $"File uploaded successfully! Reference: {fileName}";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "File upload failed");
                ModelState.AddModelError(string.Empty, $"Upload failed: {ex.Message}");
                return View(model);
            }
        }

        // GET: /Upload/Success
        [HttpGet]
        public IActionResult Success()
        {
            return View();
        }
    }
}