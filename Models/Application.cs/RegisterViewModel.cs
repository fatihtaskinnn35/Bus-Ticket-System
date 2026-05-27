// Models/Account/RegisterViewModel.cs
using System.ComponentModel.DataAnnotations;

namespace WebApplication4.Models.Account
{
    public class RegisterViewModel
    {
        // İsteğe bağlı - sen formda göndermiyorsun
        [Display(Name = "Ad")]
        public string? FirstName { get; set; }

        [Display(Name = "Soyad")]
        public string? LastName { get; set; }

        [Display(Name = "Kullanıcı adı")]
        [RegularExpression("^[a-zA-Z0-9_.-]{3,20}$", ErrorMessage = "3-20 karakter, harf/rakam/._-")]
        public string? UserName { get; set; }

        [Required, EmailAddress, Display(Name = "E-posta")]
        public string Email { get; set; } = "";

        [Required, DataType(DataType.Password), Display(Name = "Şifre")]
        [MinLength(6, ErrorMessage = "En az 6 karakter")]
        public string Password { get; set; } = "";

        [Required, DataType(DataType.Password), Display(Name = "Şifre (Tekrar)")]
        [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor")]
        public string ConfirmPassword { get; set; } = "";

        public string? ReturnUrl { get; set; }
    }
}
