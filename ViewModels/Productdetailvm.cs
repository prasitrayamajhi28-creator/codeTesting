using testingCode.Models;

namespace testingCode.ViewModels
{
    public class ProductDetailVM
    {
        public Product Product { get; set; }
        public List<Review> Reviews { get; set; } = new();
        public double AverageRating { get; set; }
        public List<Product> Similar { get; set; } = new();  // cosine similarity results
    }
}
