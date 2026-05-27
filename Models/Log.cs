using System;
using System.ComponentModel.DataAnnotations;

namespace WebApplication4.Models
{
    public class Log
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [Required]
        public string Action { get; set; }  // örn: Login, Logout

        [Required]
        public DateTime TimeStamp { get; set; }
    }
}
