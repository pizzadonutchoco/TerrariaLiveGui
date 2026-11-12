using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace LiveGuiDashboard
{
    public class PlayerItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string DisplayName => $"[{Id}] {Name}";
    }

    public class BuffItem
    {
        public int ID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = "Buff";
    }

    public partial class MainWindow : Window
    {
        private ClientWebSocket? _webSocket;
        private CancellationTokenSource? _cts;
        private readonly ObservableCollection<PlayerItem> _players = new();
        private readonly ConcurrentDictionary<int, PlayerItem> _playerDict = new();
        private bool _isUpdatingSlider = false;

        private List<BuffItem> _masterBuffList = new();

        public MainWindow()
        {
            InitializeComponent();
            CboPlayers.ItemsSource = _players;
            InitializeBuffList();
        }

        private void InitializeBuffList()
        {
            _masterBuffList = new List<BuffItem>
            {
                new BuffItem { ID = 1, Name = "Obsidian Skin", Type = "Buff" },
                new BuffItem { ID = 2, Name = "Regeneration", Type = "Buff" },
                new BuffItem { ID = 3, Name = "Swiftness", Type = "Buff" },
                new BuffItem { ID = 4, Name = "Gills", Type = "Buff" },
                new BuffItem { ID = 5, Name = "Ironskin", Type = "Buff" },
                new BuffItem { ID = 6, Name = "Mana Regeneration", Type = "Buff" },
                new BuffItem { ID = 7, Name = "Magic Power", Type = "Buff" },
                new BuffItem { ID = 8, Name = "Featherfall", Type = "Buff" },
                new BuffItem { ID = 9, Name = "Spelunker", Type = "Buff" },
                new BuffItem { ID = 10, Name = "Invisibility", Type = "Buff" },
                new BuffItem { ID = 11, Name = "Shine", Type = "Buff" },
                new BuffItem { ID = 12, Name = "Night Owl", Type = "Buff" },
                new BuffItem { ID = 13, Name = "Battle", Type = "Buff" },
                new BuffItem { ID = 14, Name = "Thorns", Type = "Buff" },
                new BuffItem { ID = 15, Name = "Water Walking", Type = "Buff" },
                new BuffItem { ID = 16, Name = "Archery", Type = "Buff" },
                new BuffItem { ID = 17, Name = "Hunter", Type = "Buff" },
                new BuffItem { ID = 18, Name = "Gravitation", Type = "Buff" },
                new BuffItem { ID = 19, Name = "Shadow Orb", Type = "Buff" },
                new BuffItem { ID = 20, Name = "Poisoned", Type = "Debuff" },
                new BuffItem { ID = 21, Name = "Potion Sickness", Type = "Debuff" },
                new BuffItem { ID = 22, Name = "Darkness", Type = "Debuff" },
                new BuffItem { ID = 23, Name = "Cursed", Type = "Debuff" },
                new BuffItem { ID = 24, Name = "On Fire!", Type = "Debuff" },
                new BuffItem { ID = 25, Name = "Tipsy", Type = "Debuff" },
                new BuffItem { ID = 26, Name = "Well Fed", Type = "Buff" },
                new BuffItem { ID = 27, Name = "Fairy (Blue)", Type = "Buff" },
                new BuffItem { ID = 28, Name = "Werewolf", Type = "Buff" },
                new BuffItem { ID = 29, Name = "Clairvoyance", Type = "Buff" },
                new BuffItem { ID = 30, Name = "Bleeding", Type = "Debuff" },
                new BuffItem { ID = 31, Name = "Confused", Type = "Debuff" },
                new BuffItem { ID = 32, Name = "Slow", Type = "Debuff" },
                new BuffItem { ID = 33, Name = "Weak", Type = "Debuff" },
                new BuffItem { ID = 34, Name = "Merfolk", Type = "Buff" },
                new BuffItem { ID = 35, Name = "Silenced", Type = "Debuff" },
                new BuffItem { ID = 36, Name = "Broken Armor", Type = "Debuff" },
                new BuffItem { ID = 37, Name = "Horrified", Type = "Debuff" },
                new BuffItem { ID = 38, Name = "The Tongue", Type = "Debuff" },
                new BuffItem { ID = 39, Name = "Cursed Inferno", Type = "Debuff" },
                new BuffItem { ID = 40, Name = "Pet Bunny", Type = "Buff" },
                new BuffItem { ID = 41, Name = "Baby Penguin", Type = "Buff" },
                new BuffItem { ID = 42, Name = "Pet Turtle", Type = "Buff" },
                new BuffItem { ID = 43, Name = "Paladin's Shield", Type = "Buff" },
                new BuffItem { ID = 44, Name = "Frostburn", Type = "Debuff" },
                new BuffItem { ID = 45, Name = "Baby Eater", Type = "Buff" },
                new BuffItem { ID = 46, Name = "Chilled", Type = "Debuff" },
                new BuffItem { ID = 47, Name = "Frozen", Type = "Debuff" },
                new BuffItem { ID = 48, Name = "Honey", Type = "Buff" },
                new BuffItem { ID = 49, Name = "Pygmies", Type = "Buff" },
                new BuffItem { ID = 50, Name = "Baby Skeleton Head", Type = "Buff" },
                new BuffItem { ID = 113, Name = "Lifeforce", Type = "Buff" },
                new BuffItem { ID = 114, Name = "Endurance", Type = "Buff" },
                new BuffItem { ID = 115, Name = "Rage", Type = "Buff" },
                new BuffItem { ID = 116, Name = "Inferno", Type = "Buff" },
                new BuffItem { ID = 117, Name = "Wrath", Type = "Buff" },
                new BuffItem { ID = 206, Name = "Plenty Satisfied", Type = "Buff" },
                new BuffItem { ID = 207, Name = "Exquisitely Stuffed", Type = "Buff" }
            };

            LstBuffs.ItemsSource = _masterBuffList;
        }

        private void TxtBuffSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string query = TxtBuffSearch.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(query))
            {
                LstBuffs.ItemsSource = _masterBuffList;
            }
            else
            {
                LstBuffs.ItemsSource = _masterBuffList
                    .Where(b => b.Name.ToLower().Contains(query) || b.ID.ToString() == query)
                    .ToList();
            }
        }

        private async void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            if (_webSocket != null && _webSocket.State == WebSocketState.Open)
            {
                await DisconnectAsync();
                return;
            }

            try
            {
                _webSocket = new ClientWebSocket();
                _cts = new CancellationTokenSource();

                TxtStatus.Text = "Connecting...";
                StatusDot.Fill = Brushes.Orange;

                await _webSocket.ConnectAsync(new Uri(TxtWsUrl.Text.Trim()), _cts.Token);

                TxtStatus.Text = "Connected";
                StatusDot.Fill = Brushes.LimeGreen;
                BtnConnect.Content = "Disconnect";

                await SendRawPayloadAsync("REQ_INITIAL_STATE");
                _ = ReceiveLoopAsync(_cts.Token);
            }
            catch (Exception ex)
            {
                TxtStatus.Text = "Error";
                StatusDot.Fill = Brushes.Red;
                AppendLog($"[ERROR] Failed to connect: {ex.Message}");
            }
        }

        private async Task DisconnectAsync()
        {
            try
            {
                _cts?.Cancel();
                if (_webSocket != null)
                {
                    if (_webSocket.State == WebSocketState.Open)
                        await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by client", CancellationToken.None);
                    _webSocket.Dispose();
                    _webSocket = null;
                }
            }
            catch { }

            TxtStatus.Text = "Disconnected";
            StatusDot.Fill = Brushes.Red;
            BtnConnect.Content = "Connect";
            _players.Clear();
            _playerDict.Clear();
        }

        private async Task ReceiveLoopAsync(CancellationToken token)
        {
            var buffer = new byte[1024 * 16];
            try
            {
                while (_webSocket != null && _webSocket.State == WebSocketState.Open && !token.IsCancellationRequested)
                {
                    var result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        string rawPayload = Encoding.UTF8.GetString(buffer, 0, result.Count);
                        Dispatcher.Invoke(() => ProcessPayload(rawPayload));
                    }
                    else if (result.MessageType == WebSocketMessageType.Close)
                    {
                        break;
                    }
                }
            }
            catch
            {
                // Connection dropped or errored out
            }
            finally
            {
                Dispatcher.Invoke(() =>
                {
                    TxtStatus.Text = "Disconnected";
                    StatusDot.Fill = Brushes.Red;
                    BtnConnect.Content = "Connect";
                    _players.Clear();
                    _playerDict.Clear();
                    AppendLog("[SYSTEM] Connection to server lost.");
                });
            }
        }

        private void ProcessPayload(string payload)
        {
            if (string.IsNullOrWhiteSpace(payload)) return;

            string[] tokens = payload.Split('|');
            string action = tokens[0].ToUpper();

            switch (action)
            {
                case "LOAD_SETTINGS":
                    if (tokens.Length > 5)
                    {
                        if (double.TryParse(tokens[1], out double timeVal))
                        {
                            _isUpdatingSlider = true;
                            SldTime.Value = timeVal;
                            _isUpdatingSlider = false;
                        }
                        AppendLog($"[SYSTEM] Server World: {tokens[3]} | Max Players: {tokens[4]} | Mode: {tokens[5]}");
                    }
                    break;

                case "TERMINAL_FEED":
                    if (tokens.Length > 1)
                        AppendLog(tokens[1]);
                    break;

                case "PLAYER_MOVE":
                    if (tokens.Length > 2 && int.TryParse(tokens[1], out int pId))
                    {
                        string pName = tokens[2];
                        UpdatePlayerList(pId, pName);
                    }
                    break;

                default:
                    AppendLog(payload);
                    break;
            }
        }

        private void UpdatePlayerList(int pId, string name)
        {
            if (!_playerDict.TryGetValue(pId, out var player))
            {
                player = new PlayerItem { Id = pId, Name = name };
                _playerDict[pId] = player;
                _players.Add(player);
                if (CboPlayers.SelectedIndex == -1) CboPlayers.SelectedIndex = 0;
            }
            else
            {
                player.Name = name;
            }
        }

        private async Task SendRawPayloadAsync(string payload)
        {
            if (_webSocket != null && _webSocket.State == WebSocketState.Open)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(payload);
                await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }

        private void AppendLog(string message)
        {
            TxtTerminalLog.AppendText(message + "\n");
            TxtTerminalLog.ScrollToEnd();
        }

        private PlayerItem? GetSelectedPlayer() => CboPlayers.SelectedItem as PlayerItem;

        // Player Actions
        private async void BtnKill_Click(object sender, RoutedEventArgs e)
        {
            if (GetSelectedPlayer() is PlayerItem p)
                await SendRawPayloadAsync($"PLAYER_ACTION|{p.Id}|KILL");
        }

        private async void BtnSlap_Click(object sender, RoutedEventArgs e)
        {
            if (GetSelectedPlayer() is PlayerItem p)
                await SendRawPayloadAsync($"PLAYER_ACTION|{p.Id}|SLAP");
        }

        private async void BtnHeal_Click(object sender, RoutedEventArgs e)
        {
            if (GetSelectedPlayer() is PlayerItem p)
                await SendRawPayloadAsync($"PLAYER_ACTION|{p.Id}|HEAL");
        }

        private async void BtnMute_Click(object sender, RoutedEventArgs e)
        {
            if (GetSelectedPlayer() is PlayerItem p)
                await SendRawPayloadAsync($"PLAYER_ACTION|{p.Id}|MUTE");
        }

        private async void BtnKick_Click(object sender, RoutedEventArgs e)
        {
            if (GetSelectedPlayer() is PlayerItem p)
                await SendRawPayloadAsync($"PLAYER_ACTION|{p.Id}|KICK");
        }

        private async void BtnBan_Click(object sender, RoutedEventArgs e)
        {
            if (GetSelectedPlayer() is PlayerItem p)
                await SendRawPayloadAsync($"TERMINAL_CMD|ban \"{p.Name}\"");
        }

        private async void BtnBuff_Click(object sender, RoutedEventArgs e)
        {
            if (GetSelectedPlayer() is PlayerItem p && LstBuffs.SelectedItem is BuffItem buff)
            {
                // Default to 60 seconds if input is invalid
                int seconds = 60;
                if (int.TryParse(TxtBuffDuration.Text.Trim(), out int parsedSeconds) && parsedSeconds > 0)
                {
                    seconds = parsedSeconds;
                }

                // Convert seconds to Terraria ticks (60 ticks = 1 second)
                int ticks = seconds * 60;

                // Payload format: GIVE_BUFF|<PlayerID>|<BuffID>|<Ticks>
                await SendRawPayloadAsync($"GIVE_BUFF|{p.Id}|{buff.ID}|{ticks}");
            }
            else
            {
                MessageBox.Show("Please select both a player and a buff from the list.", "Selection Required", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnGiveItem_Click(object sender, RoutedEventArgs e)
        {
            if (CboPlayers.SelectedItem == null)
            {
                MessageBox.Show("Please select an online player from the dropdown first!", "No Player Selected", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            dynamic selectedPlayer = CboPlayers.SelectedItem;
            string targetPlayerName = selectedPlayer.Name ?? selectedPlayer.Username ?? selectedPlayer.ToString();

            string itemIdOrName = TxtItemId.Text.Trim();
            string amount = TxtItemCount.Text.Trim();

            if (string.IsNullOrEmpty(itemIdOrName))
            {
                MessageBox.Show("Please specify an Item name or ID.", "Input Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(amount)) amount = "1";

            await SendRawPayloadAsync($"GIVE_ITEM|{itemIdOrName}|{targetPlayerName}|{amount}");
        }

        // Time Actions
        private async void BtnDay_Click(object sender, RoutedEventArgs e)
        {
            await SendRawPayloadAsync("WORLD_SETTING|TIME|27000");
        }

        private async void BtnNight_Click(object sender, RoutedEventArgs e)
        {
            await SendRawPayloadAsync("WORLD_SETTING|TIME|0");
        }

        private async void SldTime_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isUpdatingSlider) return;

            if (TxtTimeVal != null)
                TxtTimeVal.Text = $"Time: {(int)e.NewValue}";

            if (_webSocket != null && _webSocket.State == WebSocketState.Open)
                await SendRawPayloadAsync($"WORLD_SETTING|TIME|{(int)e.NewValue}");
        }

        // Console Commands
        private async void BtnSendCmd_Click(object sender, RoutedEventArgs e)
        {
            await ExecuteTerminalCmd();
        }

        private async void TxtCmdInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                await ExecuteTerminalCmd();
        }

        private async Task ExecuteTerminalCmd()
        {
            string cmd = TxtCmdInput.Text.Trim();
            if (string.IsNullOrEmpty(cmd)) return;

            if (cmd.StartsWith('/')) cmd = cmd[1..];

            await SendRawPayloadAsync($"TERMINAL_CMD|{cmd}");
            TxtCmdInput.Clear();
        }

        private async void SldWind_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isUpdatingSlider) return;

            if (TxtWindVal != null)
                TxtWindVal.Text = $"Wind Speed: {e.NewValue:F2}";

            if (_webSocket != null && _webSocket.State == WebSocketState.Open)
                await SendRawPayloadAsync($"WORLD_SETTING|WIND|{e.NewValue:F2}");
        }

        private async void SldRain_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isUpdatingSlider) return;

            if (TxtRainVal != null)
                TxtRainVal.Text = $"Rain Level: {e.NewValue:F2}";

            if (_webSocket != null && _webSocket.State == WebSocketState.Open)
                await SendRawPayloadAsync($"WORLD_SETTING|RAIN_LEVEL|{e.NewValue:F2}");
        }

        private async void BtnBroadcast_Click(object sender, RoutedEventArgs e)
        {
            await SendBroadcastAsync();
        }

        private async void TxtBroadcastMsg_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                await SendBroadcastAsync();
        }

        private async Task SendBroadcastAsync()
        {
            string message = TxtBroadcastMsg.Text.Trim();
            if (string.IsNullOrEmpty(message)) return;

            await SendRawPayloadAsync($"BROADCAST|{message}");
            TxtBroadcastMsg.Clear();
        }

        private async void BtnBloodMoon_Click(object sender, RoutedEventArgs e)
        {
            await SendRawPayloadAsync("TERMINAL_CMD|bloodmoon");
        }

        private async void BtnEclipse_Click(object sender, RoutedEventArgs e)
        {
            await SendRawPayloadAsync("TERMINAL_CMD|eclipse");
        }

        private async void BtnInvade_Click(object sender, RoutedEventArgs e)
        {
            if (CmbInvasionType.SelectedItem is ComboBoxItem selectedItem)
            {
                string invasionType = selectedItem.Tag?.ToString() ?? "goblin";
                await SendRawPayloadAsync($"TERMINAL_CMD|invasion {invasionType}");
            }
        }

        private async void BtnShutdown_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Are you sure you want to shut down the TShock server?",
                "Confirm Shutdown",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                await SendRawPayloadAsync("TERMINAL_CMD|exit");
            }
        }

        private async void BtnSetCustomTime_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(TxtCustomTime.Text.Trim(), out int customTime))
            {
                // Sends the custom time value to the server plugin
                await SendRawPayloadAsync($"WORLD_SETTING|TIME|{customTime}");
            }
            else
            {
                MessageBox.Show("Please enter a valid numeric value for the time.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private void CboPlayers_SelectionChanged(object sender, SelectionChangedEventArgs e) { }

      

        

       
       
    }
}