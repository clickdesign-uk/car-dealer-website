using System.ComponentModel.DataAnnotations;

namespace CarDealer.Core.Models;

/// <summary>A car maker, e.g. "Ford". Cars keep the name as text, so number plate lookup and CSV import still work.</summary>
public class CarBrand
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = "";

    public int SortOrder { get; set; }

    /// <summary>Hidden brands aren't offered when adding a car or shown under "Top manufacturers".</summary>
    public bool IsActive { get; set; } = true;

    public List<CarModel> Models { get; set; } = [];
}

/// <summary>A model of a brand, e.g. "Fiesta".</summary>
public class CarModel
{
    public int Id { get; set; }

    public int BrandId { get; set; }
    public CarBrand? Brand { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = "";

    public bool IsActive { get; set; } = true;

    public List<CarVariant> Variants { get; set; } = [];
}

/// <summary>A trim / engine of a model, e.g. "1.0 EcoBoost Titanium".</summary>
public class CarVariant
{
    public int Id { get; set; }

    public int ModelId { get; set; }
    public CarModel? Model { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    public bool IsActive { get; set; } = true;
}
