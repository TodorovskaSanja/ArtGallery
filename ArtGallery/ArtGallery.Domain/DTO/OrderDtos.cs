using System.ComponentModel.DataAnnotations;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;

namespace ArtGallery.Domain.DTO;

public class OrderDto
{
    public Guid Id { get; set; }

    public Guid? UserId { get; set; }

    public string Name { get; set; }

    public string Surname { get; set; }

    public string Email { get; set; }

    public string PhoneNumber { get; set; }

    public string Address { get; set; }

    public string City { get; set; }

    public string Country { get; set; }

    public ShippingMethod ShippingMethod { get; set; }

    public int ShippingPrice { get; set; }

    public int Total { get; set; }

    public DateTime WhenOrdered { get; set; }

    public List<OrderItemDto> Items { get; set; } = new();

    public static OrderDto From(Order order) => new()
    {
        Id = order.Id,
        UserId = order.UserId,
        Name = order.Name,
        Surname = order.Surname,
        Email = order.Email,
        PhoneNumber = order.PhoneNumber,
        Address = order.Address,
        City = order.City,
        Country = order.Country,
        ShippingMethod = order.ShippingMethod,
        ShippingPrice = order.ShippingPrice,
        Total = order.Total,
        WhenOrdered = order.WhenOrdered,
        Items = order.OrderArtworks?.Select(OrderItemDto.From).ToList() ?? new List<OrderItemDto>()
    };
}

public class OrderItemDto
{
    public string ArtworkName { get; set; }

    public string ArtistName { get; set; }

    public string ImageURL { get; set; }

    public int Price { get; set; }

    public static OrderItemDto From(OrderArtwork item) => new()
    {
        ArtworkName = item.ArtworkName,
        ArtistName = item.ArtworkArtistName,
        ImageURL = item.ArtworkImageURL,
        Price = item.ArtworkPrice
    };
}

// Body for checking out the current user's cart. Shipping price and total are calculated by the server.
public class CheckoutDto
{
    [Required]
    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Name { get; set; }

    [Required]
    [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Use letters only please")]
    public string Surname { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    public string PhoneNumber { get; set; }

    [Required]
    public string Address { get; set; }

    [Required]
    public string City { get; set; }

    [Required]
    public string Country { get; set; }

    public ShippingMethod ShippingMethod { get; set; }

    public Order ToModel() => new()
    {
        Name = Name,
        Surname = Surname,
        Email = Email,
        PhoneNumber = PhoneNumber,
        Address = Address,
        City = City,
        Country = Country,
        ShippingMethod = ShippingMethod
    };
}

public class CartDto
{
    public List<ArtworkDto> Items { get; set; } = new();

    // Sum of the prices of the items that are still for sale.
    public int Subtotal { get; set; }
}
