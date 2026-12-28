using ArtGallery.Domain.Common;
using ArtGallery.Domain.DTO;
using ArtGallery.Domain.Models;
using ArtGallery.Repository.Interface;
using ArtGallery.Service.Interface;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Service.Implementation
{
    public class ArtistService : IArtistService
    {
        private readonly IRepository<Artist> _artistRepository;
        private readonly IRepository<User> _userRepository;

        public ArtistService(IRepository<Artist> artistRepository, IRepository<User> userRepository)
        {
            _artistRepository = artistRepository;
            _userRepository = userRepository;
        }

        public List<ArtistListItem> GetAllWithCounts()
        {
            // The lists only show how many artworks / events an artist has. Loading all of them just to count
            // them made the artists pages slower and slower as artworks were added (found with JMeter).
            return _artistRepository.Select(a => new ArtistListItem(a, a.Artworks.Count, a.Events.Count));
        }

        public Artist GetById(Guid id)
        {
            return _artistRepository.GetById(id);
        }

        public Artist GetDetails(Guid id)
        {
            return _artistRepository.Get(
                a => a.Id == id,
                q => q.Include(a => a.Artworks).Include(a => a.Events));
        }

        public Artist GetByEmail(string email)
        {
            if (string.IsNullOrEmpty(email)) return null;

            return _artistRepository.Get(
                a => a.Email == email,
                q => q.Include(a => a.Artworks).Include(a => a.Events));
        }

        public Artist Create(Artist artist)
        {
            if (string.IsNullOrEmpty(artist.ImageURL))
                artist.ImageURL = Constants.ProfilePicture;

            artist.Id = Guid.Empty;
            artist.NumFollowers = 0;
            return _artistRepository.Insert(artist);
        }

        public Artist Update(Artist artist)
        {
            var existing = _artistRepository.GetById(artist.Id);
            if (existing == null) return null;

            existing.Name = artist.Name;
            existing.Surname = artist.Surname;
            existing.Biography = artist.Biography;
            existing.ImageURL = string.IsNullOrEmpty(artist.ImageURL) ? Constants.ProfilePicture : artist.ImageURL;
            
            return _artistRepository.Update(existing);
        }

        public void DeleteProfile(string email)
        {
            var artist = GetByEmail(email);
            if (artist == null) return;

            // Keep the artworks and events, just unlink them from the artist.
            foreach (var artwork in artist.Artworks)
                artwork.ArtistId = null;

            foreach (var ev in artist.Events)
                ev.ArtistId = null;

            _artistRepository.Delete(artist);
        }

        public void Follow(string userEmail, Guid artistId)
        {
            var user = _userRepository.Get(u => u.Email == userEmail, q => q.Include(u => u.FollowedArtists));
            var artist = _artistRepository.GetById(artistId);

            if (user == null || artist == null) return;
            if (user.FollowedArtists.Any(a => a.Id == artistId)) return;

            user.FollowedArtists.Add(artist);
            artist.NumFollowers += 1;
            _artistRepository.SaveChanges();
        }

        public void Unfollow(string userEmail, Guid artistId)
        {
            var user = _userRepository.Get(u => u.Email == userEmail, q => q.Include(u => u.FollowedArtists));
            var artist = _artistRepository.GetById(artistId);

            if (user == null || artist == null) return;

            var followed = user.FollowedArtists.FirstOrDefault(a => a.Id == artistId);
            if (followed == null) return;

            user.FollowedArtists.Remove(followed);
            artist.NumFollowers = Math.Max(0, artist.NumFollowers - 1);
            _artistRepository.SaveChanges();
        }
    }
}
