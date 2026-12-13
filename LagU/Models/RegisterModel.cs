using System.ComponentModel.DataAnnotations;

namespace LagU.Models
{
    public class RegisterModel
    {
        public string Role { get; set; } = "Seller";

        [Required(ErrorMessage = "Full name is required.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [Display(Name = "Email address")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Please confirm your password.")]
        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = "";

        // Seller-only fields
        [Display(Name = "Stall name")]
        public string? StallName { get; set; }

        [Display(Name = "Primary category")]
        public string PrimaryCategory { get; set; } = "Food";
    }
}