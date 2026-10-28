namespace TerrariaLiveGuiMobile;

public partial class GeneralPage : ContentPage
{
    public static GeneralPage? Instance { get; private set; }

    public GeneralPage()
    {
        InitializeComponent();
        Instance = this;
    }

    public void AppendTerminalLog(string message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            TxtTerminalLog.Text += message;
            // MAUI Editor doesn't have a direct ScrollToEnd out-of-the-box, but appending text keeps logs active
        });
    }

    private async void BtnBroadcast_Clicked(object sender, EventArgs e)
    {
        string message = TxtBroadcastMsg.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(message)) return;

        await MainPage.Instance?.SendRawPayloadAsync($"BROADCAST|{message}");
        TxtBroadcastMsg.Text = string.Empty;
    }

    private async void BtnShutdown_Clicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Confirm Shutdown", "Are you sure you want to shut down the TShock server?", "Yes", "No");
        if (confirm)
        {
            await MainPage.Instance?.SendRawPayloadAsync("TERMINAL_CMD|exit");
        }
    }

    private async void BtnSendCmd_Clicked(object sender, EventArgs e)
    {
        string cmd = TxtCmdInput.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(cmd)) return;

        if (cmd.StartsWith('/')) cmd = cmd[1..];

        await MainPage.Instance?.SendRawPayloadAsync($"TERMINAL_CMD|{cmd}");
        TxtCmdInput.Text = string.Empty;
    }
}