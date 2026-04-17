using System.ComponentModel.DataAnnotations;

namespace testingCode.Models
{
    public class Customer
    {
        [Key]
        public int cust_id { get; set; }
        public string cust_name { get; set; }
        public string cust_email { get; set; }
        public string cust_phone { get; set; }
        public string cust_country {  get; set; }
        public string cust_address { get; set; }
        public string cust_city { get; set; }
        public int cust_age { get; set; }
        public string cust_gender {  get; set; }
        public string cust_password { get; set; }
        public string? customer_image {  get; set; }
    }
}
