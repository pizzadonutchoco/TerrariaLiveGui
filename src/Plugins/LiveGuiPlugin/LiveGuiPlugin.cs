using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;

namespace LiveGuiPlugin
{
    [ApiVersion(2, 1)]
    public class LiveGuiPlugin : TerrariaPlugin
    {
        public override string Name => "LiveGuiPlugin";
        public override string Author => "Dashboard Admin";
        public override string Description => "WebSocket interface for LiveGUI WPF Dashboard.";
        public override Version Version => new Version(1, 0, 0);

        private HttpListener? _httpListener;
        private WebSocket? _activeWebSocket;
        private CancellationTokenSource? _cts;

        public LiveGuiPlugin(Main game) : base(game) { }

        public override void Initialize()
        {
            ServerApi.Hooks.NetGreetPlayer.Register(this, OnPlayerJoin);
            ServerApi.Hooks.ServerLeave.Register(this, OnPlayerLeave);

            StartWebSocketServer();
            _ = StartPlayerPositionLoop();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ServerApi.Hooks.NetGreetPlayer.Deregister(this, OnPlayerJoin);
                ServerApi.Hooks.ServerLeave.Deregister(this, OnPlayerLeave);

                _cts?.Cancel();
                _httpListener?.Stop();
                _activeWebSocket?.Dispose();
            }
            base.Dispose(disposing);
        }

        private void StartWebSocketServer()
        {
            try
            {
                _cts = new CancellationTokenSource();
                _httpListener = new HttpListener();
                _httpListener.Prefixes.Add("http://*:8081/");
                _httpListener.Start();

                _ = Task.Run(async () =>
                {
                    while (!_cts.Token.IsCancellationRequested)
                    {
                        var context = await _httpListener.GetContextAsync();
                        if (context.Request.IsWebSocketRequest)
                        {
                            var wsContext = await context.AcceptWebSocketAsync(null);
                            _activeWebSocket = wsContext.WebSocket;
                            _ = HandleClientAsync(_activeWebSocket, _cts.Token);
                        }
                        else
                        {
                            context.Response.StatusCode = 400;
                            context.Response.Close();
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                TShock.Log.Error($"[LiveGUI] WebSocket Server Error: {ex.Message}");
            }
        }

        private async Task HandleClientAsync(WebSocket webSocket, CancellationToken token)
        {
            var buffer = new byte[1024 * 4];
            while (webSocket.State == WebSocketState.Open && !token.IsCancellationRequested)
            {
                try
                {
                    var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        string message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                        ExecuteUiAction(message);
                    }
                    else if (result.MessageType == WebSocketMessageType.Close)
                    {
                        await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed", token);
                    }
                }
                catch
                {
                    break;
                }
            }
        }

        private void ExecuteUiAction(string payload)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(payload)) return;
                string[] tokens = payload.Split('|');
                if (tokens.Length == 0) return;

                string action = tokens[0].ToUpper();

                switch (action)
                {
                    case "REQ_INITIAL_STATE":
                        string rainValue = Main.raining ? "TRUE" : "FALSE";
                        string configData = $"LOAD_SETTINGS|{Main.time}|{rainValue}|{Main.worldName}|{Main.maxNetPlayers}|{Main.GameMode}";
                        BroadcastToUi(configData);
                        BroadcastToUi("TERMINAL_FEED|[LiveGUI] Connected and synchronized with server.");

                        // Broadcast active players
                        foreach (var p in TShock.Players.Where(p => p != null && p.Active))
                        {
                            BroadcastToUi($"PLAYER_MOVE|{p.Index}|{p.Name}|{p.X}|{p.Y}");
                        }
                        break;

                    case "WORLD_SETTING":
                        if (tokens.Length > 2)
                        {
                            string settingType = tokens[1].ToUpper();
                            string value = tokens[2].ToUpper();

                            if (settingType == "RAIN")
                            {
                                Main.raining = (value == "TRUE");
                            }
                            else if (settingType == "TIME")
                            {
                                if (double.TryParse(value, out double timeVal))
                                    Main.time = timeVal;
                            }
                            else if (settingType == "WIND")
                            {
                                if (float.TryParse(value, out float windVal))
                                {
                                    Main.windSpeedTarget = windVal;
                                    Main.windSpeedCurrent = windVal;
                                }
                            }
                            else if (settingType == "RAIN_LEVEL")
                            {
                                if (float.TryParse(value, out float rainVal))
                                {
                                    Main.maxRaining = rainVal;
                                    Main.cloudBGActive = rainVal;
                                    Main.raining = rainVal > 0.0f;
                                }
                            }

                            // Broadcast world updates to all connected game clients
                            TSPlayer.All.SendData(PacketTypes.WorldInfo);
                            BroadcastToUi($"TERMINAL_FEED|[SYSTEM] World setting updated: {settingType} = {value}");
                        }
                        break;

                    case "PLAYER_ACTION":
                        if (tokens.Length > 2)
                        {
                            int pId = int.Parse(tokens[1]);
                            string subAction = tokens[2].ToUpper();
                            var targetPlayer = TShock.Players[pId];

                            if (targetPlayer != null && targetPlayer.Active)
                            {
                                switch (subAction)
                                {
                                    case "KILL":
                                        targetPlayer.KillPlayer();
                                        BroadcastToUi($"TERMINAL_FEED|[ACTION] Killed player {targetPlayer.Name}");
                                        break;
                                    case "HEAL":
                                        targetPlayer.Heal(targetPlayer.TPlayer.statLifeMax);
                                        BroadcastToUi($"TERMINAL_FEED|[ACTION] Healed player {targetPlayer.Name}");
                                        break;
                                    case "SLAP":
                                        Commands.HandleCommand(TSPlayer.Server, $"slap \"{targetPlayer.Name}\" 10");
                                        BroadcastToUi($"TERMINAL_FEED|[ACTION] Slapped player {targetPlayer.Name}");
                                        break;
                                    case "MUTE":
                                        Commands.HandleCommand(TSPlayer.Server, $"mute \"{targetPlayer.Name}\"");
                                        BroadcastToUi($"TERMINAL_FEED|[ACTION] Toggled mute for {targetPlayer.Name}");
                                        break;
                                    case "KICK":
                                        targetPlayer.Disconnect("Kicked by Dashboard Admin");
                                        BroadcastToUi($"TERMINAL_FEED|[ACTION] Kicked player {targetPlayer.Name}");
                                        break;
                                }
                            }
                            else
                            {
                                BroadcastToUi($"TERMINAL_FEED|[ERROR] Player in slot {pId} is not online.");
                            }
                        }
                        break;

                    case "PLAYER_TP":
                        if (tokens.Length > 2)
                        {
                            int pId = int.Parse(tokens[1]);
                            int targetId = int.Parse(tokens[2]);
                            var p1 = TShock.Players[pId];
                            var p2 = TShock.Players[targetId];

                            if (p1 != null && p2 != null && p1.Active && p2.Active)
                            {
                                p1.Teleport(p2.X, p2.Y);
                                BroadcastToUi($"TERMINAL_FEED|[ACTION] Teleported {p1.Name} to {p2.Name}");
                            }
                        }
                        break;

                    case "GIVE_BUFF":
                        if (tokens.Length >= 4)
                        {
                            int.TryParse(tokens[1], out int playerId);
                            int.TryParse(tokens[2], out int buffId);
                            int.TryParse(tokens[3], out int ticks);

                            TSPlayer targetPlayer = TShock.Players[playerId];
                            if (targetPlayer != null && targetPlayer.Active)
                            {
                                targetPlayer.SetBuff(buffId, ticks);
                                BroadcastToUi($"TERMINAL_FEED|[ACTION] Applied buff ID {buffId} to {targetPlayer.Name} for {ticks / 60} seconds.");
                            }
                        }
                        break;

                    case "GIVE_ITEM":
                        if (tokens.Length >= 4)
                        {
                            string itemSearch = tokens[1];    // Item comes first
                            string playerSearch = tokens[2];  // Player comes second
                            int.TryParse(tokens[3], out int amount);
                            if (amount <= 0) amount = 1;

                            // Find Target Player
                            var matchedPlayers = TSPlayer.FindByNameOrID(playerSearch);
                            if (matchedPlayers.Count == 0)
                            {
                                BroadcastToUi($"TERMINAL_FEED|[ERROR] Player '{playerSearch}' not found.");
                                break;
                            }
                            TSPlayer targetPlayer = matchedPlayers[0];

                            // Resolve Item
                            var foundItems = TShock.Utils.GetItemByName(itemSearch);
                            if (foundItems.Count == 0)
                            {
                                BroadcastToUi($"TERMINAL_FEED|[ERROR] Item '{itemSearch}' not found.");
                                break;
                            }

                            Item item = foundItems[0];
                            targetPlayer.GiveItem(item.type, amount);

                            BroadcastToUi($"TERMINAL_FEED|[ACTION] Gave {amount}x {item.Name} to {targetPlayer.Name}");
                        }
                        break;
                    case "TERMINAL_CMD":
                        if (tokens.Length > 1)
                        {
                            // Rejoin tokens in case the command itself contained pipe characters
                            string cmd = string.Join("|", tokens.Skip(1)).Trim();

                            if (cmd.StartsWith('/'))
                                cmd = cmd[1..];

                            TShockAPI.Group serverGroup = TShock.Groups.GetGroupByName("superadmin") ?? TSPlayer.Server.Group;

                            // Execute command as the Server console player
                            bool commandHandled = Commands.HandleCommand(TSPlayer.Server, "/" + cmd);

                            if (commandHandled)
                            {
                                BroadcastToUi($"TERMINAL_FEED|[COMMAND] Executed: /{cmd}");
                            }
                            else
                            {
                                BroadcastToUi($"TERMINAL_FEED|[ERROR] Invalid or unknown command: /{cmd}");
                            }
                        }
                        break;
                    case "BROADCAST":
                        if (tokens.Length > 1)
                        {
                            string announcement = string.Join("|", tokens.Skip(1)).Trim();

                            // Broadcasts to all in-game player chat windows in bright green/cyan
                            TShock.Utils.Broadcast($"[Server Announcement] {announcement}", 0, 230, 118);

                            BroadcastToUi($"TERMINAL_FEED|[BROADCAST] Sent: {announcement}");
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                BroadcastToUi($"TERMINAL_FEED|[ERROR] {ex.Message}");
            }
        }

        private async Task StartPlayerPositionLoop()
        {
            while (_cts != null && !_cts.Token.IsCancellationRequested)
            {
                try
                {
                    foreach (var p in TShock.Players.Where(p => p != null && p.Active))
                    {
                        BroadcastToUi($"PLAYER_MOVE|{p.Index}|{p.Name}|{p.X}|{p.Y}");
                    }
                }
                catch { }

                await Task.Delay(1000); // Lightweight 1s interval pulse
            }
        }

        private void OnPlayerJoin(GreetPlayerEventArgs args)
        {
            var p = TShock.Players[args.Who];
            if (p != null)
            {
                BroadcastToUi($"TERMINAL_FEED|[CONNECT] {p.Name} joined the game.");
                BroadcastToUi($"PLAYER_MOVE|{p.Index}|{p.Name}|{p.X}|{p.Y}");
            }
        }

        private void OnPlayerLeave(LeaveEventArgs args)
        {
            var p = TShock.Players[args.Who];
            if (p != null)
            {
                BroadcastToUi($"TERMINAL_FEED|[DISCONNECT] {p.Name} left the game.");
            }
        }

        private async void BroadcastToUi(string message)
        {
            if (_activeWebSocket != null && _activeWebSocket.State == WebSocketState.Open)
            {
                try
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(message);
                    await _activeWebSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
                }
                catch { }
            }
        }
    }
}