using ArtGallery.Domain.Common;

namespace ArtGallery.Domain.Models;

public class OrderArtwork : BaseEntity
{
    public Guid OrderId { get; set; }

    public Order Order { get; set; }

    public string ArtworkName { get; set; }

    public string ArtworkArtistName { get; set; }

    public string ArtworkImageURL { get; set; }

    public int ArtworkPrice { get; set; }
}