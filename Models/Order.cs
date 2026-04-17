using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace testingCode.Models
{
  
        public class Order
        {
            [Key]
            public int order_id { get; set; }

            [Required]
          
            public int cust_id { get; set; }

            [Required]
            public decimal total_amount { get; set; }

            [Required]
            public string payment_status { get; set; } // Pending, Paid, Failed
        public string delivery_status { get; set; } = "Processing";

        public DateTime order_date { get; set; } = DateTime.Now;

        [ForeignKey("cust_id")]
        public Customer customer { get; set; }
       
            public ICollection<OrderItem> orderItems { get; set; }
        }
}


