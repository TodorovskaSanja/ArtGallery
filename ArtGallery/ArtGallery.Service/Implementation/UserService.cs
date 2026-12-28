using ArtGallery.Domain.Common;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Repository.Interface;
using ArtGallery.Service.Helpers;
using ArtGallery.Service.Interface;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Service.Implementation
{
    public class UserService : IUserService
    {
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<Artwork> _artworkRepository;
        private readonly IRepository<Order> _orderRepository;

        public UserService(
            IRepository<User> userRepository,
            IRepository<Artwork> artworkRepository,
            IRepository<Order> orderRepository)
        {
            _userRepository = userRepository;
            _artworkRepository = artworkRepository;
            _orderRepository = orderRepository;
        }

        public List<User> GetAll()
        {
            return _userRepository.GetAll().ToList();
        }

        public User GetById(Guid id)
        {
            return _userRepository.GetById(id);
        }

        public User GetDetails(Guid id)
        {
            return _userRepository.Get(
                u => u.Id == id,
                q => q.Include(u => u.FollowedArtists).ThenInclude(a => a.Artworks)
                      .Include(u => u.FavoriteArtworks)
                      .Include(u => u.Cart)
                      .Include(u => u.Tickets).ThenInclude(t => t.Event));
        }

        public User GetWithCart(Guid id)
        {
            return _userRepository.Get(
                u => u.Id == id,
                q => q.Include(u => u.Cart).ThenInclude(a => a.Artist));
        }

        public User GetWithFavorites(Guid id)
        {
            return _userRepository.Get(
                u => u.Id == id,
                q => q.Include(u => u.FavoriteArtworks).ThenInclude(a => a.Artist));
        }

        public User GetByEmail(string email)
        {
            if (string.IsNullOrEmpty(email)) return null;
            return _userRepository.Get(u => u.Email == email);
        }

        public User GetWithRelationsByEmail(string email)
        {
            if (string.IsNullOrEmpty(email)) return null;

            return _userRepository.Get(
                u => u.Email == email,
                q => q.Include(u => u.FollowedArtists)
                      .Include(u => u.Orders)
                      .Include(u => u.Tickets)
                      .Include(u => u.Cart)
                      .Include(u => u.FavoriteArtworks)
                      .Include(u => u.PurchasedArtworks));
        }

        public User Create(User user)
        {
            if (string.IsNullOrEmpty(user.ImageURL))
                user.ImageURL = Constants.ProfilePicture;

            user.Id = Guid.Empty;
            return _userRepository.Insert(user);
        }

        public User Update(User user)
        {
            var existing = _userRepository.GetById(user.Id);
            if (existing == null) return null;

            existing.Name = user.Name;
            existing.Surname = user.Surname;
            existing.ImageURL = string.IsNullOrEmpty(user.ImageURL) ? Constants.ProfilePicture : user.ImageURL;
            // Email is the link to the login account and is not editable from the form.

            return _userRepository.Update(existing);
        }

        public void DeleteProfile(string email)
        {
            var user = GetWithRelationsByEmail(email);
            if (user == null) return;

            foreach (var artist in user.FollowedArtists)
                artist.NumFollowers = Math.Max(0, artist.NumFollowers - 1);

            // Orders and tickets are kept for the gallery's records, just unlinked.
            foreach (var order in user.Orders)
                order.UserId = null;

            foreach (var ticket in user.Tickets)
                ticket.UserId = null;

            user.Orders.Clear();
            user.Tickets.Clear();
            user.Cart.Clear();
            user.FavoriteArtworks.Clear();
            user.PurchasedArtworks.Clear();
            user.FollowedArtists.Clear();

            _userRepository.Delete(user);
        }

        public void FavoriteArtwork(string userEmail, Guid artworkId)
        {
            var user = _userRepository.Get(u => u.Email == userEmail, q => q.Include(u => u.FavoriteArtworks));
            var artwork = _artworkRepository.GetById(artworkId);

            if (user == null || artwork == null) return;
            if (user.FavoriteArtworks.Any(a => a.Id == artworkId)) return;

            user.FavoriteArtworks.Add(artwork);
            _userRepository.SaveChanges();
        }

        public void UnfavoriteArtwork(string userEmail, Guid artworkId)
        {
            var user = _userRepository.Get(u => u.Email == userEmail, q => q.Include(u => u.FavoriteArtworks));
            var artwork = user?.FavoriteArtworks.FirstOrDefault(a => a.Id == artworkId);
            if (artwork == null) return;

            user.FavoriteArtworks.Remove(artwork);
            _userRepository.SaveChanges();
        }

        public void AddToCart(string userEmail, Guid artworkId)
        {
            var user = _userRepository.Get(u => u.Email == userEmail, q => q.Include(u => u.Cart));
            var artwork = _artworkRepository.GetById(artworkId);

            if (user == null || artwork == null) return;
            if (user.Cart.Any(a => a.Id == artworkId)) return;

            user.Cart.Add(artwork);
            _userRepository.SaveChanges();
        }

        public void RemoveFromCart(string userEmail, Guid artworkId)
        {
            var user = _userRepository.Get(u => u.Email == userEmail, q => q.Include(u => u.Cart));
            var artwork = user?.Cart.FirstOrDefault(a => a.Id == artworkId);
            if (artwork == null) return;

            user.Cart.Remove(artwork);
            _userRepository.SaveChanges();
        }

        public Order Checkout(Guid userId, Order order)
        {
            var user = _userRepository.Get(
                u => u.Id == userId,
                q => q.Include(u => u.Cart).ThenInclude(a => a.Artist)
                      .Include(u => u.PurchasedArtworks));

            if (user == null) return null;

            order.Id = Guid.Empty;
            order.UserId = user.Id;
            order.WhenOrdered = DateTime.Now;

            var subtotal = 0;

            foreach (var artwork in user.Cart.ToList())
            {
                // Skip anything that is no longer for sale (e.g. someone else bought it in the meantime).
                if (artwork.Status != ArtworkStatus.ForSale)
                    continue;

                subtotal += artwork.Price;
                order.Artworks.Add(artwork);
                artwork.Status = ArtworkStatus.Purchased;
                user.PurchasedArtworks.Add(artwork);

                order.OrderArtworks.Add(new OrderArtwork
                {
                    ArtworkName = artwork.Name,
                    ArtworkArtistName = artwork.Artist != null
                        ? $"{artwork.Artist.Name} {artwork.Artist.Surname}"
                        : artwork.ArtistName ?? "Unknown Artist",
                    ArtworkImageURL = artwork.ImageURL,
                    ArtworkPrice = artwork.Price
                });
            }

            user.Cart.Clear();

            // Prices are calculated here, not taken from the client.
            order.ShippingPrice = ShippingPrices.For(order.ShippingMethod);
            order.Total = subtotal + order.ShippingPrice;

            // Insert saves the order together with the cart / artwork status changes above.
            return _orderRepository.Insert(order);
        }
    }
}
