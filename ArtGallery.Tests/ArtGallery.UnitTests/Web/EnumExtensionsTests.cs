using ArtGallery.Domain.Enums;
using ArtGallery.Web.Extensions;

namespace ArtGallery.UnitTests.Web
{
    public class EnumExtensionsTests
    {
        [Theory]
        [InlineData(ArtworkStatus.NotForSale, "Not for sale")]
        [InlineData(ArtworkStatus.ForSale, "For sale")]
        [InlineData(ArtworkStatus.Purchased, "Purchased")]
        public void ToDisplayName_ArtworkStatus(ArtworkStatus value, string expected)
        {
            Assert.Equal(expected, value.ToDisplayName());
        }

        [Theory]
        [InlineData(ShippingMethod.StandardDelivery, "Standard delivery")]
        [InlineData(ShippingMethod.ExpressDelivery, "Express delivery")]
        [InlineData(ShippingMethod.Pickup, "Pickup")]
        public void ToDisplayName_ShippingMethod(ShippingMethod value, string expected)
        {
            Assert.Equal(expected, value.ToDisplayName());
        }

        [Fact]
        public void ToSelectList_SelectedValues_UsesEnumNamesAsValues()
        {
            var items = EnumExtensions.ToSelectList(ArtworkStatus.NotForSale, ArtworkStatus.ForSale);

            Assert.Equal(new[] { "NotForSale", "ForSale" }, items.Select(i => i.Value));
            Assert.Equal(new[] { "Not for sale", "For sale" }, items.Select(i => i.Text));
        }

        [Fact]
        public void ToSelectList_NoValues_ReturnsAllValues()
        {
            var items = EnumExtensions.ToSelectList<ArtworkCategory>();

            Assert.Equal(Enum.GetValues<ArtworkCategory>().Length, items.Count);
        }
    }
}
