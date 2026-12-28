using System.ComponentModel.DataAnnotations;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;

namespace ArtGallery.Domain.DTO;

public class EventDto
{
    public Guid Id { get; set; }

    public string Name { get; set; }

    public string Description { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public double DurationHours { get; set; }

    public string ImageURL { get; set; }

    public EventStatus Status { get; set; }

    public int TicketPrice { get; set; }

    public string Comment { get; set; }

    public Guid? ArtistId { get; set; }

    public string ArtistName { get; set; }

    public static EventDto From(Event ev) => new()
    {
        Id = ev.Id,
        Name = ev.Name,
        Description = ev.Description,
        StartTime = ev.StartTime,
        EndTime = ev.EndTime,
        DurationHours = ev.Duration.TotalHours,
        ImageURL = ev.ImageURL,
        Status = ev.Status,
        TicketPrice = ev.TicketPrice,
        Comment = ev.Comment,
        ArtistId = ev.ArtistId,
        ArtistName = ev.ArtistName
    };
}

// Body for creating or updating an event. EndTime is calculated as StartTime + DurationHours.
public class SaveEventDto
{
    [Required]
    public string Name { get; set; }

    [Required]
    public string Description { get; set; }

    [Required]
    public DateTime? StartTime { get; set; }

    [Range(1, 12)]
    public int DurationHours { get; set; }

    public string ImageURL { get; set; }

    [Range(0, int.MaxValue - 1)]
    public int TicketPrice { get; set; }

    public Event ToModel(Guid id = default) => new()
    {
        Id = id,
        Name = Name,
        Description = Description,
        StartTime = StartTime ?? default,
        Duration = TimeSpan.FromHours(DurationHours),
        ImageURL = ImageURL,
        TicketPrice = TicketPrice
    };
}

public class RejectEventDto
{
    [Required]
    public string Comment { get; set; }
}
