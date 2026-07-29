namespace HeartPlaylistParser.Models;

public class Song
{
    public string Name { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
    public string Album { get; set; } = "N/A";
    public string Duration { get; set; } = "N/A";
}
