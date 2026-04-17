using System.ComponentModel.DataAnnotations;

namespace testingCode.Models
{
    public class Admin
    {
    
       
            [Key]
            public int admin_id { get; set; }
            public required string admin_name { get; set; }

            public required string admin_email { get; set; }

            public required string admin_password { get; set; }
            public string? admin_image { get; set; }

    }
}

