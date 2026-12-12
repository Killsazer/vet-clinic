using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models;

public class Medication
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string Name { get; set; } = string.Empty;

    public decimal MgPerKg { get; set; }

    public decimal MinDoseMg { get; set; }
    public decimal MaxDoseMg { get; set; }

    public SpeciesFlags AllowedSpecies { get; set; }

    public static SpeciesFlags ToFlag(Species species) => species switch
    {
        Species.Dog => SpeciesFlags.Dog,
        Species.Cat => SpeciesFlags.Cat,
        Species.Rabbit => SpeciesFlags.Rabbit,
        _ => SpeciesFlags.None
    };

    public bool IsAllowedFor(Species species) => (AllowedSpecies & ToFlag(species)) != SpeciesFlags.None;
}
