using System.ComponentModel.DataAnnotations;

namespace TouristGuide.Models;

public class City
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите название города")]
    [StringLength(100)]
    [Display(Name = "Название")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите регион")]
    [StringLength(100)]
    [Display(Name = "Регион")]
    public string Region { get; set; } = string.Empty;

    [Range(0, 30_000_000, ErrorMessage = "Население должно быть неотрицательным")]
    [Display(Name = "Население")]
    public int Population { get; set; }

    [Display(Name = "Краткое описание")]
    [StringLength(500)]
    public string? ShortDescription { get; set; }

    [Display(Name = "История")]
    public string? History { get; set; }

    [Display(Name = "Фотография (URL)")]
    [StringLength(500)]
    public string? PhotoUrl { get; set; }

    [Display(Name = "Герб (URL)")]
    [StringLength(500)]
    public string? CoatOfArmsUrl { get; set; }

    public List<Attraction> Attractions { get; set; } = new();
}
