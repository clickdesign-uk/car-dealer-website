using System.ComponentModel.DataAnnotations;

namespace CarDealer.Core.Models;

public class CarPhoto
{
    public int Id { get; set; }

    public int CarId { get; set; }
    public Car? Car { get; set; }

    /// <summary>File name inside wwwroot/uploads/cars/{CarId}/.</summary>
    [Required, StringLength(200)]
    public string FileName { get; set; } = "";

    /// <summary>Lowest number is the main photo.</summary>
    public int SortOrder { get; set; }

    public string Url => $"/uploads/cars/{CarId}/{FileName}";
}
