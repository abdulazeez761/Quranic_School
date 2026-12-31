using System.ComponentModel.DataAnnotations;

namespace Hafiz.Models;

public class ContactFormViewModel
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Please enter between 2 and 120 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    [RegularExpression(@"^[0-9+\-\s()]{7,25}$", ErrorMessage = "Please enter a valid phone number.")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Please select a subject.")]
    [StringLength(120)]
    public string Subject { get; set; } = string.Empty;

    [StringLength(120)]
    public string? Plan { get; set; }

    [Required(ErrorMessage = "Please enter your message.")]
    [StringLength(2500, MinimumLength = 10, ErrorMessage = "Please write at least 10 characters.")]
    public string Message { get; set; } = string.Empty;
}
