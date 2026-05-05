using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TouristGuide.Models;

public class Attraction
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите название достопримечательности")]
    [StringLength(150)]
    [Display(Name = "Название")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Город")]
    public int CityId { get; set; }

    [ForeignKey(nameof(CityId))]
    public City? City { get; set; }

    [Display(Name = "Краткое описание")]
    [StringLength(500)]
    public string? ShortDescription { get; set; }

    [Display(Name = "История")]
    public string? History { get; set; }

    [Display(Name = "Фотография (URL)")]
    [StringLength(500)]
    public string? PhotoUrl { get; set; }

    [Display(Name = "Часы работы")]
    [StringLength(150)]
    public string? OpeningHours { get; set; }

    [Range(0, 1_000_000, ErrorMessage = "Стоимость не может быть отрицательной")]
    [Display(Name = "Стоимость посещения, ₽")]
    [Column(TypeName = "decimal(10,2)")]
    public decimal? AdmissionPrice { get; set; }
}
