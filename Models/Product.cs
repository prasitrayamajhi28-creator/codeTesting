using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace testingCode.Models
{
    public class Product
    {
      
        [Key]
        public int product_id { get; set; }

       
        public string product_name { get; set; }

        public string product_price { get; set; }

   
        public string product_dis_price { get; set; }

   
        public string product_description { get; set; }


        public string product_image { get; set; }

        // Foreign Key
        [ForeignKey("Category")]
        public int cat_id { get; set; }

        // Navigation Property
        public  Category category { get; set; }
    }
}

