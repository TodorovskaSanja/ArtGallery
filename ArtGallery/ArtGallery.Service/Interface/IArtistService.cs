using ArtGallery.Domain.DTO;
using ArtGallery.Domain.Models;

namespace ArtGallery.Service.Interface
{
    public interface IArtistService
    {
        // All artists with their number of artworks and events (counted in SQL, the artworks are not loaded).
        List<ArtistListItem> GetAllWithCounts();
        Artist GetById(Guid id);
        Artist GetDetails(Guid id);
        Artist GetByEmail(string email);

        Artist Create(Artist artist);
        Artist Update(Artist artist);

        // Removes the artist profile; their artworks and events are kept but unlinked.
        void DeleteProfile(string email);

        void Follow(string userEmail, Guid artistId);
        void Unfollow(string userEmail, Guid artistId);
    }
}
