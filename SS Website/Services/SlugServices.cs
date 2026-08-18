using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SS_Website.Services
{
    public static class SlugService
    {
        public static string GenerateSlug(string title)
        {
            string slug = title.ToLowerInvariant(); // Convert the title to lowercase (PÁP Cyr -> páp cyr)

            slug = slug.Normalize(NormalizationForm.FormD); // Normalize the string to decompose accented characters (páp cyr -> pa´p cyr)
            slug = new string(slug
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                .ToArray()); // Remove diacritics (pa´p cyr -> SS cyr)

            slug = Regex.Replace(slug, @"[^a-z0-9\s-]", ""); // This regex removes all characters that are not lowercase letters, digits, spaces, or hyphens (SS cyr -> SS cyr, but "Hello, World!" -> "hello world")

            slug = Regex.Replace(slug, @"\s+", "-").Trim('-'); // Replace spaces with hyphens and trim leading/trailing hyphens (SS cyr -> SS-cyr)

            slug = Regex.Replace(slug, @"-+", "-"); // Replace multiple consecutive hyphens with a single hyphen (SS--cyr -> SS-cyr)

            return slug; // Return the generated slug (PÁP Cyr -> SS-cyr)
        }
    }
}
