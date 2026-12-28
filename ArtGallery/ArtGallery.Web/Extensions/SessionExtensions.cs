using System.Text.Json;

namespace ArtGallery.Web.Extensions
{
    public static class SessionKeys
    {
        public const string FollowedArtists = "arts";
        public const string FavoriteArtworks = "fav-arts";
        public const string Cart = "cart";
        public const string RegisterEmail = "email";
        public const string RegisterRole = "id";
    }

    // ASP.NET Core session only stores strings/bytes, so lists of (Guid) ids are stored as JSON.
    public static class SessionListExtensions
    {
        public static void SetIdList(this ISession session, string key, IEnumerable<Guid> values)
        {
            session.SetString(key, JsonSerializer.Serialize(values?.ToList() ?? new List<Guid>()));
        }

        public static List<Guid> GetIdList(this ISession session, string key)
        {
            var json = session.GetString(key);
            if (string.IsNullOrEmpty(json)) return new List<Guid>();

            try
            {
                return JsonSerializer.Deserialize<List<Guid>>(json) ?? new List<Guid>();
            }
            catch (JsonException)
            {
                return new List<Guid>();
            }
        }

        public static void AddToIdList(this ISession session, string key, Guid value)
        {
            var list = session.GetIdList(key);
            if (!list.Contains(value)) list.Add(value);
            session.SetIdList(key, list);
        }

        public static void RemoveFromIdList(this ISession session, string key, Guid value)
        {
            var list = session.GetIdList(key);
            list.Remove(value);
            session.SetIdList(key, list);
        }
    }
}
