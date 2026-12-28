using System.ComponentModel.DataAnnotations;
using ArtGallery.Domain.Common;
using ArtGallery.Domain.Enums;

namespace ArtGallery.Domain.Models;

public class Event : BaseEntity
{
    [Required]
    public string Name { get; set; }

    [Required]
    public string Description { get; set; }

    [Required]
    public DateTime StartTime { get; set; }
    
    [Required]
    public DateTime EndTime { get; set; }

    [Required]
    public TimeSpan Duration { get; set; }

    [Display(Name = "Poster")]
    public string ImageURL { get; set; }

    public Guid? ArtistId { get; set; }

    public Artist Artist { get; set; }

    public EventStatus Status { get; set; }      // Pending, Approved, Rejected

    [Range(0, int.MaxValue - 1)]
    public int TicketPrice { get; set; }

    public string Comment { get; set; }

    public string ArtistName { get; set; }
}