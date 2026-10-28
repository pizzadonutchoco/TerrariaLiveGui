using System.Collections.ObjectModel;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace TerrariaLiveGuiMobile;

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

public partial class MainPage : ContentPage
{
    public static MainPage? Instance { get; private set; }

    private ClientWebSocket? _webSocket;
    private CancellationTokenSource? _cts;
    private readonly ObservableCollection<PlayerItem> _players = new();
    private readonly ConcurrentDictionary<int, PlayerItem> _playerDict = new();
    private List<BuffItem> _masterBuffList = new();

    public MainPage()
    {
        InitializeComponent();
        Instance = this;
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
        string query = TxtBuffSearch.Text?.Trim().ToLower() ?? string.Empty;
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

    private async void BtnConnect_Clicked(object sender, EventArgs e)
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
            StatusDot.Fill = Colors.Orange;

            if (Uri.TryCreate(TxtWsUrl.Text.Trim(), UriKind.Absolute, out Uri? uri) && uri != null)
            {
                await _webSocket.ConnectAsync(uri, _cts.Token);

                TxtStatus.Text = "Connected";
                StatusDot.Fill = Colors.LimeGreen;
                BtnConnect.Text = "Disconnect";

                await SendRawPayloadAsync("REQ_INITIAL_STATE");
                _ = Task.Run(() => ReceiveLoopAsync(_cts.Token));
            }
            else
            {
                await DisplayAlert("Invalid URL", "Please enter a valid WebSocket URL.", "OK");
                TxtStatus.Text = "Disconnected";
                StatusDot.Fill = Colors.Red;
            }
        }
        catch (Exception ex)
        {
            TxtStatus.Text = "Error";
            StatusDot.Fill = Colors.Red;
            await DisplayAlert("Connection Error", ex.Message, "OK");
        }
    }

    public async Task DisconnectAsync()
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

        MainThread.BeginInvokeOnMainThread(() =>
        {
            TxtStatus.Text = "Disconnected";
            StatusDot.Fill = Colors.Red;
            BtnConnect.Text = "Connect";
            _players.Clear();
            _playerDict.Clear();
        });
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
                    MainThread.BeginInvokeOnMainThread(() => ProcessPayload(rawPayload));
                }
                else if (result.MessageType == WebSocketMessageType.Close)
                {
                    break;
                }
            }
        }
        catch { }
        finally
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                TxtStatus.Text = "Disconnected";
                StatusDot.Fill = Colors.Red;
                BtnConnect.Text = "Connect";
                _players.Clear();
                _playerDict.Clear();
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
                        WorldPage.Instance?.UpdateSliderFromServer(timeVal);
                    }
                    GeneralPage.Instance?.AppendTerminalLog($"[SYSTEM] Server World: {tokens[3]} | Max Players: {tokens[4]} | Mode: {tokens[5]}\n");
                }
                break;

            case "TERMINAL_FEED":
                if (tokens.Length > 1)
                    GeneralPage.Instance?.AppendTerminalLog(tokens[1] + "\n");
                break;

            case "PLAYER_MOVE":
                if (tokens.Length > 2 && int.TryParse(tokens[1], out int pId))
                {
                    string pName = tokens[2];
                    UpdatePlayerList(pId, pName);
                }
                break;

            default:
                GeneralPage.Instance?.AppendTerminalLog(payload + "\n");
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
            if (CboPlayers.SelectedIndex == -1 && _players.Count > 0)
                CboPlayers.SelectedIndex = 0;
        }
        else
        {
            player.Name = name;
        }
    }

    public async Task SendRawPayloadAsync(string payload)
    {
        if (_webSocket != null && _webSocket.State == WebSocketState.Open)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(payload);
            await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }
    }

    private PlayerItem? GetSelectedPlayer() => CboPlayers.SelectedItem as PlayerItem;

    private async void BtnKill_Clicked(object sender, EventArgs e)
    {
        if (GetSelectedPlayer() is PlayerItem p)
            await SendRawPayloadAsync($"PLAYER_ACTION|{p.Id}|KILL");
    }

    private async void BtnSlap_Clicked(object sender, EventArgs e)
    {
        if (GetSelectedPlayer() is PlayerItem p)
            await SendRawPayloadAsync($"PLAYER_ACTION|{p.Id}|SLAP");
    }

    private async void BtnHeal_Clicked(object sender, EventArgs e)
    {
        if (GetSelectedPlayer() is PlayerItem p)
            await SendRawPayloadAsync($"PLAYER_ACTION|{p.Id}|HEAL");
    }

    private async void BtnMute_Clicked(object sender, EventArgs e)
    {
        if (GetSelectedPlayer() is PlayerItem p)
            await SendRawPayloadAsync($"PLAYER_ACTION|{p.Id}|MUTE");
    }

    private async void BtnKick_Clicked(object sender, EventArgs e)
    {
        if (GetSelectedPlayer() is PlayerItem p)
            await SendRawPayloadAsync($"PLAYER_ACTION|{p.Id}|KICK");
    }

    private async void BtnBan_Clicked(object sender, EventArgs e)
    {
        if (GetSelectedPlayer() is PlayerItem p)
            await SendRawPayloadAsync($"TERMINAL_CMD|ban \"{p.Name}\"");
    }

    private async void BtnGiveItem_Clicked(object sender, EventArgs e)
    {
        if (CboPlayers.SelectedItem is not PlayerItem p)
        {
            await DisplayAlert("No Player Selected", "Please select an online player from the dropdown first!", "OK");
            return;
        }

        string itemIdOrName = TxtItemId.Text?.Trim() ?? string.Empty;
        string amount = TxtItemCount.Text?.Trim() ?? "1";

        if (string.IsNullOrEmpty(itemIdOrName))
        {
            await DisplayAlert("Input Required", "Please specify an Item name or ID.", "OK");
            return;
        }

        await SendRawPayloadAsync($"GIVE_ITEM|{itemIdOrName}|{p.Name}|{amount}");
    }

    private async void BtnBuff_Clicked(object sender, EventArgs e)
    {
        if (GetSelectedPlayer() is PlayerItem p && LstBuffs.SelectedItem is BuffItem buff)
        {
            int seconds = 60;
            if (int.TryParse(TxtBuffDuration.Text?.Trim(), out int parsedSeconds) && parsedSeconds > 0)
            {
                seconds = parsedSeconds;
            }

            int ticks = seconds * 60;
            await SendRawPayloadAsync($"GIVE_BUFF|{p.Id}|{buff.ID}|{ticks}");
        }
        else
        {
            await DisplayAlert("Selection Required", "Please select both a player and a buff from the list.", "OK");
        }
    }
}