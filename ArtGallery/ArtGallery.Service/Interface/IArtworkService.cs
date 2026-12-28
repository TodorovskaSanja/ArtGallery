using ArtGallery.Domain.Models;

namespace ArtGallery.Service.Interface
{
    public interface IArtworkService
    {
        List<Artwork> GetAllWithArtists();
        Artwork GetById(Guid id);
        Artwork GetDetails(Guid id);

        // Creates an artwork for the artist with the given email. Returns null if no such artist.
        Artwork Create(Artwork artwork, string artistEmail);
        Artwork Update(Artwork artwork);
        void Delete(Guid id);

        List<Artwork> Filter(string category, string status, string searchString);

        // Puts an artwork up for sale at the given price. Returns false if it doesn't exist.
        bool Sell(Guid id, int price);
    }
}
