using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models;

public class Owner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Вкажіть ПІБ власника.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "ПІБ має містити від {2} до {1} символів.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Вкажіть номер телефону.")]
    [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон має бути у форматі +380XXXXXXXXX.")]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(100)]
    [EmailAddress(ErrorMessage = "Некоректна електронна адреса.")]
    public string? Email { get; set; }

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
}
