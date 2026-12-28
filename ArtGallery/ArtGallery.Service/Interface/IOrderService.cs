using ArtGallery.Domain.Models;

namespace ArtGallery.Service.Interface
{
    public interface IOrderService
    {
        List<Order> GetAll(Guid? userId = null);
        Order GetById(Guid id);
        Order GetDetails(Guid id);
        Order Update(Order order);
        void Delete(Guid id);
    }
}
