using ArtGallery.Domain.Common;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Repository.Interface;
using ArtGallery.Service.Interface;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Service.Implementation
{
    public class ArtworkService : IArtworkService
    {
        private readonly IRepository<Artwork> _artworkRepository;
        private readonly IRepository<Artist> _artistRepository;

        public ArtworkService(IRepository<Artwork> artworkRepository, IRepository<Artist> artistRepository)
        {
            _artworkRepository = artworkRepository;
            _artistRepository = artistRepository;
        }

        public List<Artwork> GetAllWithArtists()
        {
            return _artworkRepository.GetAll(include: q => q.Include(a => a.Artist)).ToList();
        }

        public Artwork GetById(Guid id)
        {
            return _artworkRepository.GetById(id);
        }

        public Artwork GetDetails(Guid id)
        {
            // The details page also shows how many artworks the artist has.
            return _artworkRepository.Get(
                a => a.Id == id,
                q => q.Include(a => a.Artist).ThenInclude(ar => ar.Artworks));
        }

        public Artwork Create(Artwork artwork, string artistEmail)
        {
            var artist = _artistRepository.Get(a => a.Email == artistEmail);
            if (artist == null) return null;

            artwork.Id = Guid.Empty;
            artwork.ArtistId = artist.Id;
            artwork.ArtistName = $"{artist.Name} {artist.Surname}";
            if (artwork.Status == ArtworkStatus.NotForSale)
                artwork.Price = 0;

            return _artworkRepository.Insert(artwork);
        }

        public Artwork Update(Artwork artwork)
        {
            var existing = _artworkRepository.GetById(artwork.Id);
            if (existing == null) return null;

            existing.Name = artwork.Name;
            existing.Category = artwork.Category;
            existing.Description = artwork.Description;
            existing.Year = artwork.Year;
            existing.ImageURL = artwork.ImageURL;
            existing.Status = artwork.Status;
            existing.Price = artwork.Status == ArtworkStatus.NotForSale ? 0 : artwork.Price;

            return _artworkRepository.Update(existing);
        }

        public void Delete(Guid id)
        {
            var artwork = _artworkRepository.GetById(id);
            if (artwork != null)
                _artworkRepository.Delete(artwork);
        }

        public List<Artwork> Filter(string category, string status, string searchString)
        {
            IEnumerable<Artwork> filtered = GetAllWithArtists();

            if (TryParseEnum<ArtworkCategory>(category, out var categoryValue))
                filtered = filtered.Where(a => a.Category == categoryValue);

            if (TryParseEnum<ArtworkStatus>(status, out var statusValue))
                filtered = filtered.Where(a => a.Status == statusValue);

            if (!string.IsNullOrEmpty(searchString))
            {
                var term = searchString.ToLower();
                filtered = filtered.Where(a =>
                    (a.Name != null && a.Name.ToLower().Contains(term)) ||
                    (a.ArtistName != null && a.ArtistName.ToLower().Contains(term)));
            }

            return filtered.OrderBy(a => a.Name).ToList();
        }

        // Accepts "ForSale", "For sale" or "For-sale" (any case) for ArtworkStatus.ForSale.
        private static bool TryParseEnum<TEnum>(string value, out TEnum result) where TEnum : struct, Enum
        {
            result = default;
            if (string.IsNullOrWhiteSpace(value)) return false;

            var normalized = value.Replace("-", "").Replace(" ", "");
            return !int.TryParse(normalized, out _) && Enum.TryParse(normalized, ignoreCase: true, out result);
        }

        public bool Sell(Guid id, int price)
        {
            var artwork = _artworkRepository.GetById(id);
            if (artwork == null) return false;

            artwork.Status = ArtworkStatus.ForSale;
            artwork.Price = price;
            _artworkRepository.Update(artwork);
            return true;
        }
    }
}
