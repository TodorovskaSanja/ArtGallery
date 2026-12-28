using ArtGallery.Domain.Enums;

namespace ArtGallery.Service.Helpers
{
    // Shipping prices in euros (same values as the checkout page shows).
    public static class ShippingPrices
    {
        public const int Pickup = 0;
        public const int StandardDelivery = 10;
        public const int ExpressDelivery = 25;

        public static int For(ShippingMethod method) => method switch
        {
            ShippingMethod.Pickup => Pickup,
            ShippingMethod.StandardDelivery => StandardDelivery,
            ShippingMethod.ExpressDelivery => ExpressDelivery,
            _ => throw new ArgumentOutOfRangeException(nameof(method), method, "Unknown shipping method.")
        };
    }
}
