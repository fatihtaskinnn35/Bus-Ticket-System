using System.ComponentModel.DataAnnotations;

namespace WebApplication4.Models
{
    public class Terminal
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";   // Kısa kod (örn: IST, ANK, IZM)
        public string Name { get; set; } = "";   // Otogar adı (örn: Esenler Otogarı)
        public string City { get; set; } = "";   // Şehir (örn: Istanbul)

        public override string ToString() => $"{City} - {Name}";
    }
}
