using System.ComponentModel.DataAnnotations;

namespace LagU.Models
{
    public class LoginModel
    {
        [Required(ErrorMessage = "Full name or email is required.")]
        [Display(Name = "Full name or email")]
        public string Identifier { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Keep me logged in")]
        public bool RememberMe { get; set; }
    }
}