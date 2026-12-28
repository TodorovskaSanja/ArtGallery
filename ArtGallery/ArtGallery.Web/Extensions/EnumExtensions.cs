using System.Text;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ArtGallery.Web.Extensions
{
    public static class EnumExtensions
    {
        // Turns an enum value into readable text: NotForSale -> "Not for sale", StandardDelivery -> "Standard delivery".
        public static string ToDisplayName(this Enum value)
        {
            var name = value.ToString();
            var sb = new StringBuilder(name.Length + 8);

            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (i > 0 && char.IsUpper(c))
                {
                    sb.Append(' ').Append(char.ToLowerInvariant(c));
                }
                else
                {
                    sb.Append(c);
                }
            }

            return sb.ToString();
        }

        // Dropdown items for the given enum values (all values if none are given).
        // The option value is the enum name, so it binds straight back to the enum property.
        public static List<SelectListItem> ToSelectList<TEnum>(params TEnum[] values) where TEnum : struct, Enum
        {
            var items = values.Length > 0 ? values : Enum.GetValues<TEnum>();
            return items
                .Select(v => new SelectListItem { Value = v.ToString(), Text = v.ToDisplayName() })
                .ToList();
        }
    }
}
