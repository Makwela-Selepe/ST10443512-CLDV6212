using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace ABCRetailers.Models
{
    public class FileUploadModel
    {
        [Display(Name = "Proof of Payment")]
        [Required(ErrorMessage = "Please select a file to upload")]
        [DataType(DataType.Upload)]
        public IFormFile ProofOfPayment { get; set; }

        [Display(Name = "Order ID")]
        [StringLength(8, ErrorMessage = "Order ID must be 8 characters long")]
        public string OrderId { get; set; } = string.Empty;

        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; } = string.Empty;
    }
}