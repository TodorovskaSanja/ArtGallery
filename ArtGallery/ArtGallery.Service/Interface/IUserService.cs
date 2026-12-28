using ArtGallery.Domain.Models;

namespace ArtGallery.Service.Interface
{
    // Gallery profiles of "art lover / collector" accounts.
    public interface IUserService
    {
        List<User> GetAll();
        User GetById(Guid id);
        User GetDetails(Guid id);
        User GetWithCart(Guid id);
        User GetWithFavorites(Guid id);
        User GetByEmail(string email);

        // User with followed artists, favourites, cart, orders, tickets and purchases.
        User GetWithRelationsByEmail(string email);

        User Create(User user);
        User Update(User user);

        // Removes the profile and detaches its orders, tickets and follows.
        void DeleteProfile(string email);

        void FavoriteArtwork(string userEmail, Guid artworkId);
        void UnfavoriteArtwork(string userEmail, Guid artworkId);
        void AddToCart(string userEmail, Guid artworkId);
        void RemoveFromCart(string userEmail, Guid artworkId);

        // Turns the user's cart into an order and marks the artworks as purchased.
        Order Checkout(Guid userId, Order order);
    }
}
