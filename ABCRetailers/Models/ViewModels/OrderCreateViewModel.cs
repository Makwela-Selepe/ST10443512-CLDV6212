using ABCRetailers.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ABCRetailers.Models.ViewModels
{
    public class OrderCreateViewModel
    {
        [Required(ErrorMessage = "Please select a customer")]
        [Display(Name = "Customer")]
        public string CustomerId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a product")]
        [Display(Name = "Product")]
        public string ProductId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter quantity")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public int Quantity { get; set; } = 1;

        [Required(ErrorMessage = "Please enter shipping address")]
        [Display(Name = "Shipping Address")]
        public string ShippingAddress { get; set; } = string.Empty;

        // Dropdown lists with SelectListItem for proper HTML rendering
        public List<SelectListItem> CustomerList { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> ProductList { get; set; } = new List<SelectListItem>();

        // Additional properties for product details display
        public decimal? SelectedProductPrice { get; set; }
        public int? SelectedProductStock { get; set; }
        public string? SelectedProductDescription { get; set; }
    }
}