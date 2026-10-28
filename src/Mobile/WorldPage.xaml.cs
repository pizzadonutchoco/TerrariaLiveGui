namespace TerrariaLiveGuiMobile;

public partial class WorldPage : ContentPage
{
    public static WorldPage? Instance { get; private set; }
    private bool _isUpdatingSlider = false;

    public WorldPage()
    {
        InitializeComponent();
        Instance = this;

        // Populate the invasion picker items safely in code-behind
        CmbInvasionType.ItemsSource = new List<string> { "goblin", "pirate", "frost", "martian", "pumpkin" };
        CmbInvasionType.SelectedIndex = 0;
    }

    public void UpdateSliderFromServer(double val)
    {
        _isUpdatingSlider = true;
        SldTime.Value = val;
        TxtTimeVal.Text = $"Time: {(int)val}";
        _isUpdatingSlider = false;
    }

    private async void BtnBloodMoon_Clicked(object sender, EventArgs e) => await MainPage.Instance?.SendRawPayloadAsync("TERMINAL_CMD|bloodmoon");
    private async void BtnEclipse_Clicked(object sender, EventArgs e) => await MainPage.Instance?.SendRawPayloadAsync("TERMINAL_CMD|eclipse");

    private async void BtnInvade_Clicked(object sender, EventArgs e)
    {
        if (CmbInvasionType.SelectedItem is string invasionType)
        {
            await MainPage.Instance?.SendRawPayloadAsync($"TERMINAL_CMD|invasion {invasionType}");
        }
    }

    private async void BtnDay_Clicked(object sender, EventArgs e) => await MainPage.Instance?.SendRawPayloadAsync("WORLD_SETTING|TIME|27000");
    private async void BtnNight_Clicked(object sender, EventArgs e) => await MainPage.Instance?.SendRawPayloadAsync("WORLD_SETTING|TIME|0");

    private async void SldTime_ValueChanged(object sender, ValueChangedEventArgs e)
    {
        if (_isUpdatingSlider) return;
        TxtTimeVal.Text = $"Time: {(int)e.NewValue}";
        await MainPage.Instance?.SendRawPayloadAsync($"WORLD_SETTING|TIME|{(int)e.NewValue}");
    }

    private async void BtnSetCustomTime_Clicked(object sender, EventArgs e)
    {
        if (int.TryParse(TxtCustomTime.Text?.Trim(), out int customTime))
        {
            await MainPage.Instance?.SendRawPayloadAsync($"WORLD_SETTING|TIME|{customTime}");
        }
        else
        {
            await DisplayAlert("Invalid Input", "Please enter a valid numeric value for the time.", "OK");
        }
    }

    private async void SldWind_ValueChanged(object sender, ValueChangedEventArgs e)
    {
        if (_isUpdatingSlider) return;
        TxtWindVal.Text = $"Wind Speed: {e.NewValue:F2}";
        await MainPage.Instance?.SendRawPayloadAsync($"WORLD_SETTING|WIND|{e.NewValue:F2}");
    }

    private async void SldRain_ValueChanged(object sender, ValueChangedEventArgs e)
    {
        if (_isUpdatingSlider) return;
        TxtRainVal.Text = $"Rain Level: {e.NewValue:F2}";
        await MainPage.Instance?.SendRawPayloadAsync($"WORLD_SETTING|RAIN_LEVEL|{e.NewValue:F2}");
    }
}