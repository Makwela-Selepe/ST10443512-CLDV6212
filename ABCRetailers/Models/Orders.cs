using Azure;
using Azure.Data.Tables;
using System.ComponentModel.DataAnnotations;

namespace ABCRetailers.Models
{
    public class Orders : ITableEntity
    {
        public string PartitionKey { get; set; } = "Orders";
        public string RowKey { get; set; } = Guid.NewGuid().ToString();
        public ETag ETag { get; set; }
        public DateTimeOffset? Timestamp { get; set; }

        // Order properties
        [Required]
        public string CustomerId { get; set; } = string.Empty;

        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; } = string.Empty;

        [Required]
        public string ProductId { get; set; } = string.Empty;

        [Display(Name = "Product Name")]
        public string ProductName { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public int Quantity { get; set; } = 1;

        [Display(Name = "Total Price")]
        public decimal TotalPrice { get; set; }

        [Required]
        public string Status { get; set; } = "Pending";

        [Required]
        [Display(Name = "Shipping Address")]
        public string ShippingAddress { get; set; } = string.Empty;

        [Display(Name = "Order Date")]
        public DateTimeOffset OrderDate { get; set; } = DateTimeOffset.UtcNow;

        // Display Order ID (short version of RowKey)
        [Display(Name = "Order ID")]
        public string OrderId => RowKey.Substring(0, 8).ToUpper();

        // Additional properties for file upload reference
        public string? ProofOfPaymentFileName { get; set; }
        public DateTimeOffset? PaymentUploadDate { get; set; }
    }
}