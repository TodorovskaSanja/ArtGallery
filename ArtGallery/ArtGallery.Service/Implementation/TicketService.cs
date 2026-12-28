using System.Linq.Expressions;
using ArtGallery.Domain.Models;
using ArtGallery.Repository.Interface;
using ArtGallery.Service.Interface;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Service.Implementation
{
    public class TicketService : ITicketService
    {
        private readonly IRepository<Ticket> _ticketRepository;
        private readonly IRepository<Event> _eventRepository;

        public TicketService(IRepository<Ticket> ticketRepository, IRepository<Event> eventRepository)
        {
            _ticketRepository = ticketRepository;
            _eventRepository = eventRepository;
        }

        public List<Ticket> GetAll(Guid? userId = null)
        {
            Expression<Func<Ticket, bool>> predicate = null;
            if (userId.HasValue)
                predicate = t => t.UserId == userId.Value;

            return _ticketRepository.GetAll(
                predicate: predicate,
                include: q => q.Include(t => t.Event).Include(t => t.User)).ToList();
        }

        public Ticket GetById(Guid id)
        {
            return _ticketRepository.GetById(id);
        }

        public Ticket GetDetails(Guid id)
        {
            return _ticketRepository.Get(
                t => t.Id == id,
                q => q.Include(t => t.Event).Include(t => t.User));
        }

        public Ticket Create(Ticket ticket)
        {
            ticket.Id = Guid.Empty;
            ticket.WhenBought = DateTime.Now;

            // The price is calculated here, not taken from the client: ticket price × number of tickets.
            var ev = ticket.EventId.HasValue ? _eventRepository.GetById(ticket.EventId.Value) : null;
            if (ev != null)
            {
                ticket.Price = ev.TicketPrice * ticket.NumTickets;
            }

            return _ticketRepository.Insert(ticket);
        }

        public Ticket Update(Ticket ticket)
        {
            var existing = _ticketRepository.GetById(ticket.Id);
            if (existing == null) return null;

            existing.EventId = ticket.EventId;
            existing.UserId = ticket.UserId;
            existing.NumTickets = ticket.NumTickets;
            existing.Price = ticket.Price;
            existing.WhenBought = ticket.WhenBought;

            return _ticketRepository.Update(existing);
        }

        public void Delete(Guid id)
        {
            var ticket = _ticketRepository.GetById(id);
            if (ticket != null)
                _ticketRepository.Delete(ticket);
        }
    }
}
