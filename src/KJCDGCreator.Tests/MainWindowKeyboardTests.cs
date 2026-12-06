using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using KJCDGCreator.Audio.Timing;
using KJCDGCreator.Editor.ViewModels;
using KJCDGCreator.Editor.Views;

[assembly: AvaloniaTestApplication(typeof(KJCDGCreator.Tests.KeyboardTestAppBuilder))]

namespace KJCDGCreator.Tests;

public static class KeyboardTestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<Editor.App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

public sealed class MainWindowKeyboardTests
{
    [AvaloniaFact]
    public void Space_WithPlayButtonFocused_TapsWithoutPausingOrRepeating()
    {
        var (window, viewModel, audio) = OpenEditor();
        try
        {
            Press(window, PhysicalKey.P);
            audio.Advance(TimeSpan.FromSeconds(1));
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);

            Assert.True(audio.IsPlaying);
            Assert.Equal("1 timed / 2 untimed", viewModel.TimingCounts);

            audio.Advance(TimeSpan.FromSeconds(1));
            Press(window, PhysicalKey.Space);
            Assert.True(audio.IsPlaying);
            Assert.Equal("2 timed / 1 untimed", viewModel.TimingCounts);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void P_TogglesPlayback_AndEscapeStopsAndRewinds()
    {
        var (window, viewModel, audio) = OpenEditor();
        try
        {
            Press(window, PhysicalKey.P);
            Assert.True(audio.IsPlaying);
            audio.Advance(TimeSpan.FromSeconds(2));
            Press(window, PhysicalKey.P);
            Assert.False(audio.IsPlaying);
            Assert.Equal(TimeSpan.FromSeconds(2), audio.CurrentTime);

            Press(window, PhysicalKey.P);
            Assert.True(audio.IsPlaying);
            Press(window, PhysicalKey.Escape);
            Assert.False(audio.IsPlaying);
            Assert.Equal(TimeSpan.Zero, audio.CurrentTime);
            Assert.Equal("Play", viewModel.PlayPauseButtonText);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void TimingKeys_InLyricsField_AllowTypingWithoutControllingPlayback()
    {
        var (window, viewModel, audio) = OpenEditor();
        try
        {
            Press(window, PhysicalKey.P);
            audio.Advance(TimeSpan.FromSeconds(1));
            var lyrics = window.GetVisualDescendants().OfType<TextBox>().Single(box => box.AcceptsReturn);
            Assert.True(lyrics.Focus());
            lyrics.CaretIndex = lyrics.Text!.Length;

            Press(window, PhysicalKey.Space);
            window.KeyTextInput(" ");
            Press(window, PhysicalKey.P);
            window.KeyTextInput("p");
            Press(window, PhysicalKey.Escape);

            Assert.EndsWith(" p", lyrics.Text);
            Assert.True(audio.IsPlaying);
            Assert.Equal(TimeSpan.FromSeconds(1), audio.CurrentTime);
            Assert.Equal("0 timed / 3 untimed", viewModel.TimingCounts);
        }
        finally
        {
            window.Close();
        }
    }

    private static (MainWindow Window, MainWindowViewModel ViewModel, MockAudioTimeSource Audio) OpenEditor()
    {
        var audio = new MockAudioTimeSource();
        var viewModel = new MainWindowViewModel(new TestAudioTimeSourceFactory(_ => audio))
        {
            RawLyricsText = "One two three",
            SourceMp3Path = "/music/source.mp3"
        };
        viewModel.BuildProjectForSave();
        viewModel.RefreshTapTimingState();
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.True(window.FindControl<Button>("PlayPauseTimingButton")!.Focus());
        return (window, viewModel, audio);
    }

    private static void Press(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
    }
}
