using System.Linq.Expressions;
using ArtGallery.Domain.Models;
using ArtGallery.Repository.Interface;
using ArtGallery.Service.Interface;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Service.Implementation
{
    public class OrderService : IOrderService
    {
        private readonly IRepository<Order> _orderRepository;

        public OrderService(IRepository<Order> orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public List<Order> GetAll(Guid? userId = null)
        {
            Expression<Func<Order, bool>> predicate = null;
            if (userId.HasValue)
                predicate = o => o.UserId == userId.Value;

            // The order lists only show the order and its items (OrderArtworks, the snapshot taken at checkout).
            // Also loading the user and every purchased artwork with its artist made "my orders" slow under load.
            return _orderRepository.GetAll(
                predicate: predicate,
                include: q => q.Include(o => o.OrderArtworks)).ToList();
        }

        public Order GetById(Guid id)
        {
            return _orderRepository.GetById(id);
        }

        public Order GetDetails(Guid id)
        {
            return _orderRepository.Get(
                o => o.Id == id,
                q => q.Include(o => o.User)
                      .Include(o => o.Artworks).ThenInclude(a => a.Artist)
                      .Include(o => o.OrderArtworks));
        }

        public Order Update(Order order)
        {
            var existing = _orderRepository.GetById(order.Id);
            if (existing == null) return null;

            existing.UserId = order.UserId;
            existing.Name = order.Name;
            existing.Surname = order.Surname;
            existing.Email = order.Email;
            existing.PhoneNumber = order.PhoneNumber;
            existing.Address = order.Address;
            existing.City = order.City;
            existing.Country = order.Country;
            existing.ShippingMethod = order.ShippingMethod;
            existing.ShippingPrice = order.ShippingPrice;
            existing.Total = order.Total;
            existing.WhenOrdered = order.WhenOrdered;

            return _orderRepository.Update(existing);
        }

        public void Delete(Guid id)
        {
            var order = _orderRepository.GetById(id);
            if (order != null)
                _orderRepository.Delete(order);
        }
    }
}
