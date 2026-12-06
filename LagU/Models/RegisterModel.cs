using System.ComponentModel.DataAnnotations;

namespace LagU.Models
{
    public class RegisterModel
    {
        [Required]
        public string Role { get; set; } = "Seller"; // "Seller" or "Buyer"

        [Required(ErrorMessage = "Full name is required.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        // Required conditionally if Role == "Seller"
        [Display(Name = "Stall name")]
        public string? StallName { get; set; }

        [Display(Name = "Primary category")]
        public string? PrimaryCategory { get; set; } = "Food";
    }
}