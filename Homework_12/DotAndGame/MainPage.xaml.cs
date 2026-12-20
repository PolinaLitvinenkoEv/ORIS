using System.Collections.ObjectModel;
using DotAndGame.Graphics;
using DotAndGame.Services;
using DotAndGame.Shared;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly TcpGameClient _client = new();
    private readonly GameFieldDrawable _gameField = new();
    public ObservableCollection<Player> Players { get; } = new();

    public MainPage()
    {
        InitializeComponent();
        GameGraphicsView.Drawable = _gameField;
        PlayersCollectionView.ItemsSource = Players;
        _client.MessageReceived += OnMessageReceived;
    }

    private async void ConnectButton_Clicked(object sender, EventArgs e)
    {
        string userName = UserNameEntry.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(userName)) return;

        try
        {
            await _client.ConnectAsync("127.0.0.1", 8888, userName);

            LoginLayout.IsVisible = false;
            GameLayout.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка подключения", ex.Message, "ОК");
        }
    }

    private async void GameGraphicsView_StartInteraction(object sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0) return;
        if (GameGraphicsView.Width <= 0 || GameGraphicsView.Height <= 0) return;

        float x = (float)(e.Touches[0].X / GameGraphicsView.Width);
        float y = (float)(e.Touches[0].Y / GameGraphicsView.Height);

        if (x < 0 || x > 1 || y < 0 || y > 1) return;

        await _client.SendPointAsync(x, y);
    }

    private void OnMessageReceived(GameMessage msg)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (msg.Type == "GameState")
            {
                Players.Clear();
                foreach (var p in msg.Players ?? new List<Player>())
                {
                    Players.Add(p);
                }

                _gameField.Points.Clear();
                foreach (var pt in msg.Points ?? new List<GamePoint>())
                {
                    _gameField.Points.Add(pt);
                }

                GameGraphicsView.Invalidate();
            }
            else if (msg.Type == "Players")
            {
                Players.Clear();
                foreach (var p in msg.Players ?? new List<Player>())
                {
                    Players.Add(p);
                }
            }
            else if (msg.Type == "PointAdded")
            {
                _gameField.Points.Add(new GamePoint
                {
                    X = msg.X,
                    Y = msg.Y,
                    PlayerId = msg.PlayerId!,
                    Color = msg.Color!
                });
                GameGraphicsView.Invalidate();
            }
        });
    }
}