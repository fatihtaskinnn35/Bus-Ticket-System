using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication4.Models
{
    [Table("AppLogs")]  // tablo adı AppLogs olacak
    public class AppLog
    {
        [Key]
        public int Id { get; set; }

        // Kullanıcı GUID (Identity.NameIdentifier)
        [Required]
        [MaxLength(128)]
        public string UserId { get; set; }

        // Opsiyonel: Kullanıcının email adresi (ClaimTypes.Email)
        [MaxLength(256)]
        public string UserEmail { get; set; }

        // Yapılan işlem (ör: "Login", "Buy Ticket", "Create Trip")
        [Required]
        [MaxLength(200)]
        public string Action { get; set; }

        // Log zamanı
        [Required]
        public DateTime TimeStamp { get; set; } = DateTime.Now;

        // Log seviyesi (Info, Warn, Error vs.)
        [MaxLength(40)]
        public string Level { get; set; } = "Info";

        // Opsiyonel: Hata mesajı veya detay
        public string ExceptionMessage { get; set; }
    }
}
