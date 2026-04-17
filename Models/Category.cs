using System.ComponentModel.DataAnnotations;

namespace testingCode.Models
{
    public class Category
    {
        [Key]
        public int cat_id { get; set; }
        [Required]
        public string cat_name { get; set; }
        public List<Product> product { get; set; }


    }
}
