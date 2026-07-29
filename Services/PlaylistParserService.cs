using System.Net;
using System.Text.RegularExpressions;
using HeartPlaylistParser.Models;
using HtmlAgilityPack;

namespace HeartPlaylistParser.Services;

public class PlaylistParserService
{
    private readonly HttpClient _httpClient = new();

    public PlaylistParserService()
    {
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/124 Safari/537.36");
    }

    public async Task<Playlist> ParseAsync(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("Enter a valid HTTP or HTTPS URL.");
        }

        string html = await _httpClient.GetStringAsync(uri);

        var document = new HtmlDocument();
        document.LoadHtml(html);

        Playlist playlist = new()
        {
            Name = GetPlaylistName(document),
            Description = GetDescription(document),
            AvatarUrl = GetAvatarUrl(document, uri),
            Songs = GetSongs(document)
        };

        if (playlist.Songs.Count == 0)
        {
            throw new InvalidOperationException("Songs were not found on this page.");
        }

        return playlist;
    }

    private static string GetPlaylistName(HtmlDocument document)
    {
        HtmlNode? node = document.DocumentNode.SelectSingleNode("//h1");
        string value = Clean(node?.InnerText);

        if (!string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        return Clean(document.DocumentNode.SelectSingleNode("//title")?.InnerText);
    }

    private static string GetDescription(HtmlDocument document)
    {
        HtmlNode? meta = document.DocumentNode.SelectSingleNode(
            "//meta[@name='description']");

        string description = Clean(meta?.GetAttributeValue("content", string.Empty));

        if (!string.IsNullOrWhiteSpace(description))
        {
            return description;
        }

        HtmlNode? heading = document.DocumentNode.SelectSingleNode("//h1");
        HtmlNode? paragraph = heading?.SelectSingleNode("following::p[1]");
        return Clean(paragraph?.InnerText);
    }

    private static string GetAvatarUrl(HtmlDocument document, Uri pageUri)
    {
        HtmlNode? image = document.DocumentNode.SelectSingleNode(
            "//meta[@property='og:image']");

        string url = image?.GetAttributeValue("content", string.Empty) ?? string.Empty;

        if (string.IsNullOrWhiteSpace(url))
        {
            HtmlNode? logo = document.DocumentNode.SelectSingleNode(
                "//img[contains(translate(@alt, 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 'abcdefghijklmnopqrstuvwxyz'), 'heart')]");
            url = logo?.GetAttributeValue("src", string.Empty) ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(url))
        {
            return string.Empty;
        }

        return Uri.TryCreate(url, UriKind.Absolute, out Uri? absolute)
            ? absolute.ToString()
            : new Uri(pageUri, url).ToString();
    }

    private static List<Song> GetSongs(HtmlDocument document)
    {
        List<Song> songs = [];
        HtmlNodeCollection? headings = document.DocumentNode.SelectNodes("//h3");

        if (headings is null)
        {
            return songs;
        }

        foreach (HtmlNode heading in headings)
        {
            HtmlNode? container = FindSongContainer(heading);

            if (container is null)
            {
                continue;
            }

            HtmlNode? image = container.SelectSingleNode(
                ".//img[contains(translate(@alt, 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 'abcdefghijklmnopqrstuvwxyz'), 'artwork')]");

            string imageAlt = Clean(image?.GetAttributeValue("alt", string.Empty));
            string title = Regex.Replace(imageAlt, "\\s+artwork$", string.Empty, RegexOptions.IgnoreCase);
            string headingText = Clean(heading.InnerText);

            if (string.IsNullOrWhiteSpace(title))
            {
                continue;
            }

            string artist = headingText.StartsWith(title, StringComparison.OrdinalIgnoreCase)
                ? headingText[title.Length..].Trim()
                : headingText;

            if (string.IsNullOrWhiteSpace(artist))
            {
                continue;
            }

            Song song = new()
            {
                Name = title,
                Artist = artist,
                Album = "N/A",
                Duration = "N/A"
            };

            bool alreadyAdded = songs.Any(item =>
                item.Name.Equals(song.Name, StringComparison.OrdinalIgnoreCase) &&
                item.Artist.Equals(song.Artist, StringComparison.OrdinalIgnoreCase));

            if (!alreadyAdded)
            {
                songs.Add(song);
            }
        }

        return songs;
    }

    private static HtmlNode? FindSongContainer(HtmlNode heading)
    {
        HtmlNode? current = heading.ParentNode;

        for (int i = 0; i < 4 && current is not null; i++)
        {
            string text = Clean(current.InnerText);
            bool hasTime = Regex.IsMatch(text, @"\b\d{1,2}:\d{2}\s*(am|pm)\b", RegexOptions.IgnoreCase);
            bool hasArtwork = current.SelectSingleNode(
                ".//img[contains(translate(@alt, 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 'abcdefghijklmnopqrstuvwxyz'), 'artwork')]") is not null;

            if (hasTime && hasArtwork)
            {
                return current;
            }

            current = current.ParentNode;
        }

        return null;
    }

    private static string Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        string decoded = WebUtility.HtmlDecode(value);
        return Regex.Replace(decoded, @"\s+", " ").Trim();
    }
}
