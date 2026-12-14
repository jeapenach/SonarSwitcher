using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Gaming.XboxGameBar;
using Windows.Storage;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace SonarWidget
{
    public sealed partial class MainPage : Page
    {
        private XboxGameBarWidget _widget;               // null si se abre fuera de Game Bar
        private readonly SonarClient _sonar = new SonarClient();
        private bool _loading;                           // evita aplicar cambios mientras se rellenan los combos
        private readonly List<ComboBox> _channelCombos;
        private readonly List<ComboBox> _presetCombos;

        private List<PresetItem> _allPresets = new List<PresetItem>();
        private Dictionary<string, string> _selectedPresets = new Dictionary<string, string>();
        private bool _micMuted;

        public MainPage()
        {
            InitializeComponent();
            _channelCombos = new List<ComboBox> { GameCombo, ChatCombo, MediaCombo, AuxCombo, MicCombo };
            _presetCombos = new List<ComboBox> { PresetGameCombo, PresetChatCombo, PresetMediaCombo, PresetAuxCombo, PresetMicCombo };
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            LblAll.Text = Loc.T("all_outputs");
            AllCombo.PlaceholderText = Loc.T("all_placeholder");
            LblGame.Text = LblPGame.Text = Loc.T("game");
            LblChat.Text = LblPChat.Text = Loc.T("chat");
            LblMedia.Text = LblPMedia.Text = Loc.T("media");
            LblAux.Text = LblPAux.Text = Loc.T("aux");
            LblMic.Text = LblPMic.Text = Loc.T("mic");
            PresetsHeader.Text = Loc.T("presets");
            RefreshButton.Content = Loc.T("refresh");
            ToolTipService.SetToolTip(GearButton, Loc.T("advanced"));
            PortLabel.Text = Loc.T("port_label");
            PortHelp.Text = Loc.T("port_help");
            ShowAllCheck.Content = Loc.T("show_all");
            ShowAllHelp.Text = Loc.T("show_all_help");
            UpdateMuteButton();
        }

        // ---- Ajuste guardado: mostrar todos los presets de juego ----
        private static bool ShowAllGamePresets
        {
            get
            {
                try
                {
                    var v = ApplicationData.Current.LocalSettings.Values["ShowAllGamePresets"];
                    return v is bool b && b;
                }
                catch { return false; }
            }
            set
            {
                try { ApplicationData.Current.LocalSettings.Values["ShowAllGamePresets"] = value; } catch { }
            }
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            _widget = e.Parameter as XboxGameBarWidget;
            base.OnNavigatedTo(e);
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            PortBox.Text = _sonar.GgPort.ToString();
            _loading = true;
            ShowAllCheck.IsChecked = ShowAllGamePresets;
            _loading = false;
            await RefreshAsync();
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(PortBox.Text, out var port) && port > 0 && port < 65536)
                _sonar.GgPort = port;
            await RefreshAsync();
        }

        private void Gear_Click(object sender, RoutedEventArgs e)
        {
            AdvancedPanel.Visibility = AdvancedPanel.Visibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        private async System.Threading.Tasks.Task RefreshAsync()
        {
            _loading = true;
            RefreshButton.IsEnabled = false;
            try
            {
                StatusText.Text = Loc.T("connecting");
                await _sonar.ConnectAsync();
                var devices = await _sonar.GetDevicesAsync();
                var reds = await _sonar.GetRedirectionsAsync();

                var outputs = devices.Where(d => !d.IsCapture).ToList();
                var mics = devices.Where(d => d.IsCapture).ToList();

                AllCombo.ItemsSource = outputs;
                foreach (var cb in _channelCombos)
                {
                    var channel = (string)cb.Tag;
                    var list = channel == SonarClient.MicChannel ? mics : outputs;
                    cb.ItemsSource = list;
                    reds.TryGetValue(channel, out var currentId);
                    cb.SelectedItem = list.FirstOrDefault(d => d.Id == currentId);
                }
                SyncAllCombo(outputs, reds);
                StatusText.Text = Loc.T("ready");

                // Presets y silencio del micrófono: si fallan, los dispositivos siguen funcionando.
                try
                {
                    _allPresets = await _sonar.GetPresetsAsync();
                    _selectedPresets = await _sonar.GetSelectedPresetsAsync();
                    PopulatePresetCombos();
                    _micMuted = await _sonar.GetMicMutedAsync();
                    UpdateMuteButton();
                }
                catch (Exception ex)
                {
                    StatusText.Text = Loc.F("presets_unavailable", ex.Message);
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = Loc.F("connect_error", ex.Message);
            }
            finally
            {
                _loading = false;
                RefreshButton.IsEnabled = true;
            }
        }

        // ---------------- Dispositivos ----------------

        // Si las 4 salidas apuntan al mismo dispositivo, el combo "Todas" lo refleja.
        private void SyncAllCombo(List<DeviceItem> outputs, Dictionary<string, string> reds)
        {
            var ids = SonarClient.OutputChannels.Select(c => reds.TryGetValue(c, out var id) ? id : null).Distinct().ToList();
            AllCombo.SelectedItem = ids.Count == 1 ? outputs.FirstOrDefault(d => d.Id == ids[0]) : null;
        }

        private async void Channel_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loading) return;
            var cb = (ComboBox)sender;
            if (!(cb.SelectedItem is DeviceItem dev)) return;
            await ApplyAsync(new[] { (string)cb.Tag }, dev);
        }

        private async void All_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loading) return;
            if (!(AllCombo.SelectedItem is DeviceItem dev)) return;
            await ApplyAsync(SonarClient.OutputChannels, dev);
        }

        private async System.Threading.Tasks.Task ApplyAsync(IEnumerable<string> channels, DeviceItem dev)
        {
            var list = channels.ToList();
            _loading = true;   // los combos se actualizan por codigo sin re-disparar cambios
            try
            {
                StatusText.Text = Loc.F("applying", dev.Name);
                foreach (var ch in list)
                    await _sonar.SetRedirectionAsync(ch, dev.Id);

                // Verificar que Sonar realmente quedó con el valor pedido
                var reds = await _sonar.GetRedirectionsAsync();
                var failed = list.Where(ch => !reds.TryGetValue(ch, out var id) || id != dev.Id).ToList();

                foreach (var cb in _channelCombos.Where(c => list.Contains((string)c.Tag)))
                {
                    var src = ((IEnumerable<DeviceItem>)cb.ItemsSource);
                    reds.TryGetValue((string)cb.Tag, out var currentId);
                    cb.SelectedItem = src.FirstOrDefault(d => d.Id == currentId);
                }
                SyncAllCombo(((IEnumerable<DeviceItem>)AllCombo.ItemsSource).ToList(), reds);

                StatusText.Text = failed.Count == 0
                    ? Loc.F("applied", dev.Name)
                    : Loc.F("not_applied", string.Join(", ", failed));
            }
            catch (Exception ex)
            {
                StatusText.Text = Loc.F("apply_error", ex.Message);
            }
            finally
            {
                _loading = false;
            }
        }

        // ---------------- Presets ----------------

        // Presets "estandar" del canal Juego: Custom, favoritos de GG y los genericos (no son de un juego concreto).
        private static bool IsGenericGamePreset(PresetItem p)
        {
            return !p.IsPreset
                || p.IsFavorite
                || p.Name == "Flat"
                || p.Name == "FPS Footsteps"
                || p.Name.StartsWith("Music:", StringComparison.Ordinal)
                || p.Name.StartsWith("Movie:", StringComparison.Ordinal);
        }

        private void PopulatePresetCombos()
        {
            var wasLoading = _loading;
            _loading = true;
            try
            {
                foreach (var cb in _presetCombos)
                {
                    var vad = SonarClient.PresetChannelOf((string)cb.Tag);
                    _selectedPresets.TryGetValue(vad, out var selectedId);

                    IEnumerable<PresetItem> q = _allPresets.Where(p => p.Channel == vad);
                    if (vad == "game" && !ShowAllGamePresets)
                        q = q.Where(p => p.Id == selectedId || IsGenericGamePreset(p));   // el activo siempre se muestra

                    var list = q.OrderBy(p => p.IsPreset ? 1 : 0)                          // Custom primero
                                .ThenBy(p => p.IsFavorite ? 0 : 1)                         // luego favoritos
                                .ThenBy(p => p.IsFavorite ? p.FavoritePosition : 0)
                                .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
                                .ToList();
                    cb.ItemsSource = list;
                    cb.SelectedItem = list.FirstOrDefault(p => p.Id == selectedId);
                }
            }
            finally
            {
                _loading = wasLoading;
            }
        }

        private async void Preset_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loading) return;
            var cb = (ComboBox)sender;
            if (!(cb.SelectedItem is PresetItem preset)) return;

            _loading = true;
            try
            {
                StatusText.Text = Loc.F("applying", preset.Name);
                await _sonar.SelectPresetAsync(preset.Id);

                // Verificar que Sonar realmente quedó con ese preset
                _selectedPresets = await _sonar.GetSelectedPresetsAsync();
                var vad = SonarClient.PresetChannelOf((string)cb.Tag);
                var ok = _selectedPresets.TryGetValue(vad, out var nowId) && nowId == preset.Id;
                if (!ok) PopulatePresetCombos();   // volver a mostrar el preset que realmente está activo
                StatusText.Text = ok ? Loc.F("preset_ok", preset.Name) : Loc.F("preset_fail", preset.Name);
            }
            catch (Exception ex)
            {
                StatusText.Text = Loc.F("apply_error", ex.Message);
            }
            finally
            {
                _loading = false;
            }
        }

        private void ShowAll_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            ShowAllGamePresets = ShowAllCheck.IsChecked == true;
            PopulatePresetCombos();
        }

        // ---------------- Silencio del micrófono ----------------

        private void UpdateMuteButton()
        {
            if (_micMuted)
            {
                MuteButton.Content = Loc.T("muted");
                MuteButton.Background = new SolidColorBrush(Colors.Firebrick);
                MuteButton.Foreground = new SolidColorBrush(Colors.White);
            }
            else
            {
                MuteButton.Content = Loc.T("mute");
                MuteButton.ClearValue(Control.BackgroundProperty);
                MuteButton.ClearValue(Control.ForegroundProperty);
            }
        }

        private async void Mute_Click(object sender, RoutedEventArgs e)
        {
            MuteButton.IsEnabled = false;
            try
            {
                var target = !_micMuted;
                await _sonar.SetMicMutedAsync(target);
                _micMuted = await _sonar.GetMicMutedAsync();   // leer de vuelta: es lo que Sonar realmente tiene
                UpdateMuteButton();
                StatusText.Text = _micMuted != target
                    ? Loc.T("mute_fail")
                    : Loc.T(_micMuted ? "mic_muted_ok" : "mic_unmuted_ok");
            }
            catch (Exception ex)
            {
                StatusText.Text = Loc.F("apply_error", ex.Message);
            }
            finally
            {
                MuteButton.IsEnabled = true;
            }
        }
    }
}
