using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Media;
using CommunityToolkit.Maui.Views;
using Plugin.Maui.Audio;
using System.Collections.ObjectModel;
using System.Text.Json;
using Microsoft.Maui.Storage;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace YourAppNamespace
{
    public partial class MainPage : ContentPage
    {
        public class Track
        {
            public string Title { get; set; }
            public string FilePath { get; set; }
            public byte[] FileBytes { get; set; }
        }

        public ObservableCollection<Track> AllTracks { get; set; } = new();
        public ObservableCollection<Track> FilteredTracks { get; set; } = new();

        int _currentIndex = -1;
        bool _isPlaying = false;

        public MainPage()
        {
            InitializeComponent();
            BindingContext = this;

            AllTracks.Add(new Track { Title = "Przykład 1", FilePath = "" });
            AllTracks.Add(new Track { Title = "Przykład 2", FilePath = "" });
            ApplyFilter();

            Device.StartTimer(TimeSpan.FromMilliseconds(500), () =>
            {
                UpdateSliderFromMedia();
                return true;
            });
        }

        void ApplyFilter(string query = "")
        {
            var q = query?.Trim()?.ToLower() ?? "";
            FilteredTracks.Clear();
            foreach (var t in AllTracks.Where(t => string.IsNullOrEmpty(q) || (t.Title ?? "").ToLower().Contains(q)))
                FilteredTracks.Add(t);
        }

        void SearchEntry_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter(e.NewTextValue);
        }

        void SearchButton_Clicked(object sender, EventArgs e)
        {
            ApplyFilter(SearchEntry.Text);
        }

        async void TracksCollectionView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var track = e.CurrentSelection?.FirstOrDefault() as Track;
            if (track != null)
            {
                _currentIndex = AllTracks.IndexOf(track);
                await PlayTrackAsync(track);
            }
        }

        async void AddButton_Clicked(object sender, EventArgs e)
        {
            try
            {
                var result = await FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "Wybierz plik audio",
                    FileTypes = FilePickerFileType.Audio
                });

                if (result != null)
                {
                    using var stream = await result.OpenReadAsync();
                    using var ms = new MemoryStream();
                    await stream.CopyToAsync(ms);
                    var bytes = ms.ToArray();

                    var title = Path.GetFileNameWithoutExtension(result.FileName);
                    var track = new Track { Title = title, FilePath = result.FullPath ?? result.FileName, FileBytes = bytes };
                    AllTracks.Add(track);
                    ApplyFilter(SearchEntry.Text);
                    _currentIndex = AllTracks.IndexOf(track);
                    await PlayTrackAsync(track);
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Błąd", $"Nie udało się dodać pliku: {ex.Message}", "OK");
            }
        }

        async Task PlayTrackAsync(Track track)
        {
            try
            {
                if (track == null) return;

                NowPlayingLabel.Text = track.Title;

                if (track.FileBytes != null && track.FileBytes.Length > 0)
                {
                    mediaElement.Source = MediaSource.FromStream(() => new MemoryStream(track.FileBytes));
                }
                else if (!string.IsNullOrEmpty(track.FilePath) && File.Exists(track.FilePath))
                {
                    mediaElement.Source = MediaSource.FromFile(track.FilePath);
                }
                else
                {
                    await DisplayAlert("Brak pliku", "Plik nie jest dostępny (może został przeniesiony).", "OK");
                    return;
                }

                mediaElement.Play();
                _isPlaying = true;
                PlayPauseButton.Text = "⏸";
                await Task.Delay(300);
                UpdateSliderFromMedia();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Błąd odtwarzania", ex.Message, "OK");
            }
        }

        void PlayPauseButton_Clicked(object sender, EventArgs e)
        {
            if (_isPlaying)
            {
                mediaElement.Pause();
                _isPlaying = false;
                PlayPauseButton.Text = "▶";
            }
            else
            {
                mediaElement.Play();
                _isPlaying = true;
                PlayPauseButton.Text = "⏸";
            }
        }

        void PrevButton_Clicked(object sender, EventArgs e)
        {
            if (AllTracks.Count == 0) return;
            _currentIndex = (_currentIndex <= 0) ? AllTracks.Count - 1 : _currentIndex - 1;
            var track = AllTracks.ElementAtOrDefault(_currentIndex);
            _ = PlayTrackAsync(track);
            TracksCollectionView.SelectedItem = track;
        }

        void NextButton_Clicked(object sender, EventArgs e)
        {
            if (AllTracks.Count == 0) return;
            _currentIndex = (_currentIndex >= AllTracks.Count - 1) ? 0 : _currentIndex + 1;
            var track = AllTracks.ElementAtOrDefault(_currentIndex);
            _ = PlayTrackAsync(track);
            TracksCollectionView.SelectedItem = track;
        }

        void UpdateSliderFromMedia()
        {
            try
            {
                if (mediaElement == null) return;
                var duration = mediaElement.Duration;
                if (duration.HasValue && duration.Value.TotalSeconds > 0)
                {
                    PositionSlider.Maximum = duration.Value.TotalSeconds;
                    PositionSlider.Value = mediaElement.Position.TotalSeconds;
                    DurationLabel.Text = $"{FormatTime(mediaElement.Position)} / {FormatTime(duration.Value)}";
                }
                else
                {
                    PositionSlider.Maximum = 1;
                    PositionSlider.Value = 0;
                    DurationLabel.Text = "00:00";
                }
            }
            catch
            {
            }
        }

        string FormatTime(TimeSpan ts)
        {
            return $"{(int)ts.TotalMinutes:00}:{ts.Seconds:00}";
        }

        bool _isSeeking = false;

        void PositionSlider_ValueChanged(object sender, ValueChangedEventArgs e)
        {
            if (_isSeeking) return;
            if (Math.Abs(e.NewValue - e.OldValue) < 0.5) return;
            try
            {
                _isSeeking = true;
                mediaElement.Position = TimeSpan.FromSeconds(e.NewValue);
            }
            finally
            {
                _isSeeking = false;
            }
        }

        void MediaElement_MediaEnded(object sender, EventArgs e)
        {
            NextButton_Clicked(this, EventArgs.Empty);
        }

        async void BookmarkButton_Clicked(object sender, EventArgs e)
        {
            await DisplayAlert("Zakładka", "Funkcja zakładek (placeholder).", "OK");
        }
    }
}
