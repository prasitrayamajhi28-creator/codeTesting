using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace testingCode.Models
{
    [Table("tbl_wishlist")]
    public class Wishlist
    {
        [Key]
        public int wishlist_id { get; set; }

        public int cust_id { get; set; }

        public int product_id { get; set; }

        public DateTime added_date { get; set; } = DateTime.Now;

        [ForeignKey("cust_id")]
        public Customer customer { get; set; }

        [ForeignKey("product_id")]
        public Product product { get; set; }
    }
}