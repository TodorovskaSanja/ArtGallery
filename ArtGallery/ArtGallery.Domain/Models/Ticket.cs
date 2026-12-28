using System.ComponentModel.DataAnnotations;
using ArtGallery.Domain.Common;

namespace ArtGallery.Domain.Models;

public class Ticket : BaseEntity
{
    public Guid? EventId { get; set; }

    public Event Event { get; set; }

    public Guid? UserId { get; set; }

    public User User { get; set; }

    [Required]
    public int NumTickets { get; set; }

    public int Price { get; set; }

    public DateTime WhenBought { get; set; }
}