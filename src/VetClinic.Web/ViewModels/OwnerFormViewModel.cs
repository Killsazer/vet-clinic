using System.ComponentModel.DataAnnotations;
using VetClinic.Web.Models;

namespace VetClinic.Web.ViewModels;

public class OwnerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Вкажіть ПІБ власника.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "ПІБ має містити від 2 до 100 символів.")]
    public string? FullName { get; set; }

    [Required(ErrorMessage = "Вкажіть номер телефону.")]
    [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон має бути у форматі +380XXXXXXXXX.")]
    public string? Phone { get; set; }

    [MaxLength(100, ErrorMessage = "Електронна адреса має містити до 100 символів.")]
    [EmailAddress(ErrorMessage = "Некоректна електронна адреса.")]
    public string? Email { get; set; }

    public bool IsNew => Id == 0;

    public static OwnerFormViewModel From(Owner owner) => new()
    {
        Id = owner.Id,
        FullName = owner.FullName,
        Phone = owner.Phone,
        Email = owner.Email
    };

    public Owner ToOwner() => new()
    {
        Id = Id,
        FullName = FullName!.Trim(),
        Phone = Phone!.Trim(),
        Email = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim()
    };
}
