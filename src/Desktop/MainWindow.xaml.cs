using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace TerrariaLiveGuiApp
{
    public partial class MainWindow : Window
    {
        private ClientWebSocket? _webSocket;
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();

        public MainWindow()
        {
            // FIX 1: Corrected from InitiatorComponent to InitializeComponent
            InitializeComponent();
            Loaded += MainWindow_Loaded;
            Closing += MainWindow_Closing;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _webSocket = new ClientWebSocket();
            try
            {
                await _webSocket.ConnectAsync(new Uri("ws://localhost:8081/"), _cts.Token);
                StatusText.Text = "Connected to Server!";
                StatusText.Foreground = Brushes.LightGreen;

                _ = Task.Run(ReceiveLoop, _cts.Token);
            }
            catch (Exception ex)
            {
                StatusText.Text = "Connection Failed.";
                StatusText.Foreground = Brushes.Red;
                MessageBox.Show($"Could not connect to the TShock plugin. Make sure the server is running!\n\nDetails: {ex.Message}");
            }
        }

        private async Task ReceiveLoop()
        {
            var buffer = new byte[1024 * 8];
            while (_webSocket?.State == WebSocketState.Open && !_cts.Token.IsCancellationRequested)
            {
                try
                {
                    var result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        string data = Encoding.UTF8.GetString(buffer, 0, result.Count);
                        Dispatcher.Invoke(() => HandleIncomingData(data));
                    }
                }
                catch
                {
                    break;
                }
            }
        }

        private void HandleIncomingData(string rawPayload)
        {
            if (string.IsNullOrWhiteSpace(rawPayload)) return;

            string[] tokens = rawPayload.Split('|');
            if (tokens.Length == 0) return;

            string action = tokens[0].ToUpper();

            switch (action)
            {
                case "TERMINAL_FEED":
                    if (tokens.Length > 1)
                    {
                        TerminalLog.AppendText(tokens[1] + "\n");
                        TerminalLog.ScrollToEnd();
                    }
                    break;

                case "PLAYER_MOVE":
                    if (tokens.Length > 3)
                    {
                        string pId = tokens[1];
                        float x = float.Parse(tokens[2]);
                        float y = float.Parse(tokens[3]);
                        UpdateMapWithPlayerLocation(pId, x, y);
                    }
                    break;

                case "TILE_EDIT":
                    if (tokens.Length > 2)
                    {
                        TerminalLog.AppendText($"Block updated at X: {tokens[1]}, Y: {tokens[2]}\n");
                    }
                    break;
            }
        }

        private void UpdateMapWithPlayerLocation(string id, float x, float y)
        {
            double canvasX = (x / 16.0) % (MapCanvas.ActualWidth > 0 ? MapCanvas.ActualWidth : 800);
            double canvasY = (y / 16.0) % (MapCanvas.ActualHeight > 0 ? MapCanvas.ActualHeight : 600);

            string dotTag = $"PlayerDot_{id}";
            Ellipse? playerDot = null;

            foreach (var child in MapCanvas.Children)
            {
                if (child is Ellipse el && el.Tag?.ToString() == dotTag)
                {
                    playerDot = el;
                    break;
                }
            }

            if (playerDot == null)
            {
                playerDot = new Ellipse { Width = 12, Height = 12, Fill = Brushes.Crimson, Tag = dotTag };
                MapCanvas.Children.Add(playerDot);
            }

            Canvas.SetLeft(playerDot, canvasX);
            Canvas.SetTop(playerDot, canvasY);
        }

        private void MapCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Point mousePos = e.GetPosition(MapCanvas);
            int guessedTileX = (int)(mousePos.X * 4);
            int guessedTileY = (int)(mousePos.Y * 4);
            int actionType = (e.ChangedButton == MouseButton.Left) ? 1 : -1;

            SendNetworkPacket($"EDIT_TILE|{guessedTileX}|{guessedTileY}|{actionType}");
        }

        private void TimeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            SendNetworkPacket($"WORLD_SETTING|TIME|{e.NewValue}");
        }

        private void RainToggle_Checked(object sender, RoutedEventArgs e) => SendNetworkPacket("WORLD_SETTING|RAIN|TRUE");
        private void RainToggle_Unchecked(object sender, RoutedEventArgs e) => SendNetworkPacket("WORLD_SETTING|RAIN|FALSE");
        private void HardmodeToggle_Checked(object sender, RoutedEventArgs e) => SendNetworkPacket("WORLD_SETTING|HARDMODE|TRUE");
        private void HardmodeToggle_Unchecked(object sender, RoutedEventArgs e) => SendNetworkPacket("WORLD_SETTING|HARDMODE|FALSE");

        private void GiveZenith_Click(object sender, RoutedEventArgs e) => SendNetworkPacket("GIVE_ITEM|0|4956|1");
        private void GiveBuff_Click(object sender, RoutedEventArgs e) => SendNetworkPacket("ADD_BUFF|0|11|600");

        private void SendCmd_Click(object sender, RoutedEventArgs e) => ExecuteInputText();
        private void TerminalInput_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) ExecuteInputText(); }

        private void ExecuteInputText()
        {
            if (string.IsNullOrWhiteSpace(TerminalInput.Text)) return;
            SendNetworkPacket($"TERMINAL_CMD|{TerminalInput.Text}");
            TerminalInput.Clear();
        }

        private async void SendNetworkPacket(string data)
        {
            if (_webSocket != null && _webSocket.State == WebSocketState.Open)
            {
                try
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(data);
                    await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
                }
                catch
                {
                    // Catch connection loss silently 
                }
            }
        }

        // FIX 2: Corrected parameter type signature to match modern .NET WPF layout specifications cleanly
        private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            _cts.Cancel();
            _webSocket?.Dispose();
        }
    }
}
