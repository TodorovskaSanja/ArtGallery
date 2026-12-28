using ArtGallery.Domain.Models;

namespace ArtGallery.Service.Interface
{
    public interface ITicketService
    {
        List<Ticket> GetAll(Guid? userId = null);
        Ticket GetById(Guid id);
        Ticket GetDetails(Guid id);
        Ticket Create(Ticket ticket);
        Ticket Update(Ticket ticket);
        void Delete(Guid id);
    }
}
