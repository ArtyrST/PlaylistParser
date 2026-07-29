using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HeartPlaylistParser.Models;
using HeartPlaylistParser.Services;

namespace HeartPlaylistParser.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly PlaylistParserService _parserService = new();
    private readonly HttpClient _httpClient = new();

    [ObservableProperty]
    private string _url = "https://www.heart.co.uk/radio/last-played-songs/";

    [ObservableProperty]
    private string _playlistName = "Playlist Parser";

    [ObservableProperty]
    private string _description = "Enter a playlist page URL and press Load.";

    [ObservableProperty]
    private Bitmap? _avatar;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public ObservableCollection<Song> Songs { get; } = [];

    [RelayCommand]
    private async Task LoadPlaylistAsync()
    {
        try
        {
            IsLoading = true;
            StatusMessage = "Loading...";

            Playlist playlist = await _parserService.ParseAsync(Url);

            PlaylistName = playlist.Name;
            Description = playlist.Description;

            Songs.Clear();
            foreach (Song song in playlist.Songs)
            {
                Songs.Add(song);
            }

            Avatar = await LoadImageAsync(playlist.AvatarUrl);
            StatusMessage = $"Loaded {Songs.Count} songs.";
        }
        catch (Exception exception)
        {
            StatusMessage = exception.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task<Bitmap?> LoadImageAsync(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        try
        {
            byte[] bytes = await _httpClient.GetByteArrayAsync(url);
            return new Bitmap(new MemoryStream(bytes));
        }
        catch
        {
            return null;
        }
    }
}
