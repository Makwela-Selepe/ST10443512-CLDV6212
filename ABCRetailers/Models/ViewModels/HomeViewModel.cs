using ABCRetailers.Models;
using System.Collections.Generic;

namespace ABCRetailers.Models.ViewModels
{
    public class HomeViewModel
    {
        public int CustomersCount { get; set; }
        public int ProductsCount { get; set; }
        public int OrdersCount { get; set; }

        public List<Products> FeaturedProducts { get; set; } = new List<Products>();
    }
}
