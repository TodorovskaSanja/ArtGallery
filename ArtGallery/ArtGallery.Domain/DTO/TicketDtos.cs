using System.ComponentModel.DataAnnotations;
using ArtGallery.Domain.Models;

namespace ArtGallery.Domain.DTO;

public class TicketDto
{
    public Guid Id { get; set; }

    public Guid? EventId { get; set; }

    public string EventName { get; set; }

    public DateTime? EventStartTime { get; set; }

    public Guid? UserId { get; set; }

    public int NumTickets { get; set; }

    // Total price for all tickets (ticket price × number of tickets).
    public int Price { get; set; }

    public DateTime WhenBought { get; set; }

    public static TicketDto From(Ticket ticket) => new()
    {
        Id = ticket.Id,
        EventId = ticket.EventId,
        EventName = ticket.Event?.Name,
        EventStartTime = ticket.Event?.StartTime,
        UserId = ticket.UserId,
        NumTickets = ticket.NumTickets,
        Price = ticket.Price,
        WhenBought = ticket.WhenBought
    };
}

public class BuyTicketDto
{
    [Required]
    public Guid? EventId { get; set; }

    [Range(1, 10)]
    public int NumTickets { get; set; }
}
