using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace _0xVOID;

public partial class MainWindow
{
    private void HandleShortcut(object sender, KeyEventArgs e) => ApplyShortcut(e, Keyboard.Modifiers);

    internal void ApplyShortcut(KeyEventArgs e, ModifierKeys modifiers)
    {
        if (!_ready || e.Handled) return;
        if (e.Key == Key.Escape)
        {
            if (SettingsPanel.IsVisible) CloseSettings();
            else if (AddPanel.IsVisible) CancelAdd_Click(this, e);
            else if (PlaylistDrawer.IsVisible) SetPlaylistExpanded(false);
            else return;
            e.Handled = true;
            return;
        }
        if (Keyboard.FocusedElement is TextBoxBase) return;

        if (modifiers == ModifierKeys.None)
        {
            if (e.Key == Key.Enter && StationList.IsKeyboardFocusWithin)
            {
                if (!_playing) SetPlaying(true);
            }
            else if (e.Key == Key.Space && Keyboard.FocusedElement is not ButtonBase)
            {
                if (!e.IsRepeat) Play_Click(this, e);
            }
            else return;
        }
        else if (modifiers == ModifierKeys.Control)
        {
            if (e.IsRepeat && e.Key is not (Key.Up or Key.Down)) return;
            switch (e.Key)
            {
                case Key.Space: Play_Click(this, e); break;
                case Key.S: SetPlaying(false); break;
                case Key.Left: SelectRelative(-1); break;
                case Key.Right: SelectRelative(1); break;
                case Key.Up: VolumeSlider.Value = Math.Min(100, VolumeSlider.Value + 5); break;
                case Key.Down: VolumeSlider.Value = Math.Max(0, VolumeSlider.Value - 5); break;
                case Key.F: Favorite_Click(this, e); break;
                case Key.P: Pin_Click(this, e); break;
                case Key.L:
                    CloseSettings();
                    PlaylistToggle_Click(this, e);
                    if (PlaylistDrawer.IsVisible)
                    {
                        StationList.ScrollIntoView(StationList.SelectedItem);
                        StationList.UpdateLayout();
                        (StationList.ItemContainerGenerator.ContainerFromIndex(StationList.SelectedIndex) as ListBoxItem)?.Focus();
                    }
                    break;
                case Key.N:
                    CloseSettings();
                    SetPlaylistExpanded(true);
                    Add_Click(this, e);
                    break;
                case Key.OemComma: Settings_Click(this, e); break;
                case Key.V:
                    var choices = Modes.Children.OfType<Button>().ToArray();
                    int current = Array.FindIndex(choices, b => (string)b.Content == Spectrum.Mode);
                    Mode_Click(choices[(current + 1) % choices.Length], e);
                    break;
                default: return;
            }
        }
        else return;
        e.Handled = true;
    }
}

