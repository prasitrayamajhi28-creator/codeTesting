using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace testingCode.Models
{
    [Table("tbl_review")]   // explicitly sets the table name
    public class Review
    {
        [Key]
        public int review_id { get; set; }

        [Required]
        public int product_id { get; set; }

        [Required]
        public int cust_id { get; set; }

        [Required]
        public int rating { get; set; }        // 1 to 5

        public string review_text { get; set; } = "";

        public DateTime review_date { get; set; } = DateTime.Now;

        // Navigation properties — EF uses these to build FK constraints
        // Must match EXACT DbSet property names in ApplicationDbContext
        [ForeignKey("product_id")]
        public Product product { get; set; }

        [ForeignKey("cust_id")]
        public Customer customer { get; set; }
    }
}
