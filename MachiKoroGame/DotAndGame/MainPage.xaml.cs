using System.Collections.ObjectModel;
using System.ComponentModel;
using DotAndGame.Services;
using DotAndGame.Shared;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;
using Microsoft.Maui.Graphics;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly TcpGameClient _client = new();
    public ObservableCollection<PlayerViewModel> Players { get; } = new();

    private List<GameCard> _currentMarketCards = new();
    private Dictionary<string, Label> _marketRemainingLabels = new();

    private string _myName = string.Empty;
    private GameCard? _selectedCard;
    private bool _isMyTurn = false;
    private bool _isSelectedCardMarket = false;
    private int _lastProcessedDiceResult = -1;

    private string? _currentPendingChoiceId;
    private string? _selectedMyCardId;
    private string? _selectedTheirCardId;

    private string MyPlayerId =>
        Players.FirstOrDefault(p => p.Name == _myName)?.Player.Id ?? string.Empty;

    public MainPage()
    {
        InitializeComponent();
        this.BindingContext = this;
        _client.MessageReceived += OnMessageReceived;
        UpdateActionButtonsLayout();
    }

    private async void ShowRulesButton_Clicked(object sender, EventArgs e)
    {
        RulesOverlay.Opacity = 0;
        RulesOverlay.IsVisible = true;
        await RulesOverlay.FadeTo(1, 250, Easing.CubicOut);
    }

    private async void CloseRulesButton_Clicked(object sender, EventArgs e)
    {
        await RulesOverlay.FadeTo(0, 200, Easing.CubicIn);
        RulesOverlay.IsVisible = false;
    }

    private async void ConnectButton_Clicked(object sender, EventArgs e)
    {
        string name = UserNameEntry.Text?.Trim() ?? "";
        string email = EmailEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
        {
            await DisplayAlert("Ошибка", "Заполните корректные имя и email", "ОК");
            return;
        }

        try
        {
            _myName = name;
            await _client.ConnectAsync("127.0.0.1", 8888, name, email);

            LoginLayout.IsVisible = false;
            GameLayout.Opacity = 0;
            GameLayout.IsVisible = true;
            await GameLayout.FadeTo(1, 300);
        }
        catch (Exception ex) { await DisplayAlert("Ошибка", ex.Message, "ОК"); }
    }

    private void ExitButton_Clicked(object sender, EventArgs e)
    {
        _client.Disconnect();
        _myName = string.Empty;
        Players.Clear();
        _currentMarketCards.Clear();
        _marketRemainingLabels.Clear();
        MarketLayout.Children.Clear();
        MyLandmarksLayout.Children.Clear();
        MyBusinessesLayout.Children.Clear();
        DiceLabel.Text = "?";
        StatusLabel.Text = "Ожидание игроков...";
        _lastProcessedDiceResult = -1;
        _currentPendingChoiceId = null;
        TargetChoiceOverlay.IsVisible = false;
        CardExchangeOverlay.IsVisible = false;
        CardSelectOverlay.IsVisible = false;
        VentureFundButton.IsVisible = false;
        RerollButton.IsVisible = false;
        RollButton.IsVisible = true;
        UpdateActionButtonsLayout();

        GameLayout.IsVisible = false;
        LoginLayout.IsVisible = true;
    }

    private async void RollButton_Clicked(object sender, EventArgs e)
    {
        var me = Players.FirstOrDefault(p => p.Name == _myName)?.Player;
        bool hasStation = me != null && me.OwnedCardIds.Contains("station") && !me.ClosedCards.Contains("station");

        if (hasStation)
        {
            RollButton.IsEnabled = false;
            string action = await DisplayActionSheet("Бросок кубиков", "Отмена", null, "Бросить 1 кубик", "Бросить 2 кубика");

            if (action == "Бросить 1 кубик")
                await _client.SendActionAsync("RollDice", "1");
            else if (action == "Бросить 2 кубика")
                await _client.SendActionAsync("RollDice", "2");
            else
                RollButton.IsEnabled = true;
        }
        else
        {
            RollButton.IsEnabled = false;
            await _client.SendActionAsync("RollDice", "1");
        }
    }

    private async void RerollButton_Clicked(object sender, EventArgs e)
    {
        RerollButton.IsEnabled = false;
        await _client.SendActionAsync("RerollDice");
    }

    private async void EndTurnButton_Clicked(object sender, EventArgs e)
    {
        EndTurnButton.IsEnabled = false;
        await _client.SendEndTurnAsync();
    }

    private async void VentureFundButton_Clicked(object sender, EventArgs e)
    {
        VentureFundButton.IsEnabled = false;
        await _client.SendActionAsync("ContributeVentureFund");
    }

    private void UpdateActionButtonsLayout()
    {
        var visibleButtons = new List<Button>();
        if (RollButton.IsVisible) visibleButtons.Add(RollButton);
        if (RerollButton.IsVisible) visibleButtons.Add(RerollButton);
        if (VentureFundButton.IsVisible) visibleButtons.Add(VentureFundButton);
        if (EndTurnButton.IsVisible) visibleButtons.Add(EndTurnButton);

        ActionButtonsGrid.ColumnDefinitions.Clear();

        for (int i = 0; i < visibleButtons.Count; i++)
            ActionButtonsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });

        for (int i = 0; i < visibleButtons.Count; i++)
        {
            Grid.SetColumn(visibleButtons[i], i);
            Grid.SetColumnSpan(visibleButtons[i], 1);
        }
    }

    private async void OnMessageReceived(GameMessage msg)
    {
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (msg.Type == "Error")
            {
                await DisplayAlert("Ошибка подключения", msg.Name, "ОК");

                _client.Disconnect();
                _myName = string.Empty;

                GameLayout.IsVisible = false;
                LoginLayout.IsVisible = true;

                return;
            }

            if (msg.Type == "GameState")
            {
                var previousCoins = Players.ToDictionary(p => p.Player.Id, p => p.Coins);

                _currentMarketCards = msg.MarketCards ?? new List<GameCard>();

                if (Players.Count != (msg.Players?.Count ?? 0))
                {
                    Players.Clear();
                    if (msg.Players != null)
                    {
                        for (int i = 0; i < msg.Players.Count; i++)
                        {
                            var p = msg.Players[i];
                            Players.Add(new PlayerViewModel { Player = p });
                        }
                    }
                }

                if (msg.Players != null)
                {
                    for (int i = 0; i < msg.Players.Count; i++)
                    {
                        var pvm = Players[i];
                        pvm.Player = msg.Players[i];
                        bool isTurn = (i == msg.CurrentPlayerIndex);
                        pvm.IsCurrentTurn = isTurn;
                        pvm.TurnText = isTurn ? (pvm.Name == _myName ? "Ваш ход" : $"Ход: {pvm.Name}") : "";
                        pvm.RefreshData();
                    }
                }

                UpdateMarketUI();
                UpdateMyCardsUI();

                foreach (var pvm in Players)
                {
                    if (previousCoins.TryGetValue(pvm.Player.Id, out int oldVal))
                    {
                        int delta = pvm.Coins - oldVal;
                        if (delta != 0) pvm.ShowCoinPopup(delta);
                    }
                }

                if (msg.IsGameOver)
                {
                    if (msg.WinnerName == _myName)
                    {
                        WinLabel.Text = msg.WinnerName;
                        WinOverlay.Opacity = 0;
                        WinOverlay.IsVisible = true;
                        await WinOverlay.FadeTo(1, 400);
                        _ = PlayFireworksAsync(FireworksContainer);
                    }
                    else
                    {
                        LoseLabel.Text = $"Победил: {msg.WinnerName}!";
                        LoseOverlay.Opacity = 0;
                        LoseOverlay.IsVisible = true;
                        await LoseOverlay.FadeTo(1, 400);
                    }

                    DisableMarket();
                    return;
                }

                if (msg.DiceResult > 0 && msg.DiceResult != _lastProcessedDiceResult)
                {
                    _lastProcessedDiceResult = msg.DiceResult;
                    DiceLabel.Text = msg.DiceResult.ToString();

                    _ = DiceLabel.ScaleTo(1.4, 150, Easing.CubicOut).ContinueWith(_ => DiceLabel.ScaleTo(1, 150, Easing.CubicIn));
                }
                else if (msg.DiceResult == 0)
                {
                    _lastProcessedDiceResult = -1;
                }

                if (msg.Players != null && msg.Players.Count < 4)
                {
                    StatusLabel.Text = $"Ожидание игроков ({msg.Players.Count}/4)...";
                    RollButton.IsEnabled = false; EndTurnButton.IsEnabled = false;
                    RerollButton.IsVisible = false;
                    VentureFundButton.IsVisible = false;
                    DisableMarket();
                }
                else if (msg.Players != null)
                {
                    var current = msg.Players[msg.CurrentPlayerIndex];
                    bool isMyTurn = (current.Name == _myName);
                    _isMyTurn = isMyTurn;

                    var me = Players.FirstOrDefault(p => p.Name == _myName)?.Player;
                    bool hasBuiltFund = me != null && me.OwnedCardIds.Contains("venture_fund") && !me.ClosedCards.Contains("venture_fund");
                    bool canContribute = isMyTurn && !msg.HasContributedToVentureFundThisTurn && hasBuiltFund && me != null && me.Coins >= 1;
                    VentureFundButton.IsVisible = canContribute;
                    VentureFundButton.IsEnabled = canContribute;

                    if (isMyTurn)
                    {
                        if (!msg.HasRolledThisTurn)
                        {
                            StatusLabel.Text = "Бросайте кубик!";
                            RollButton.IsEnabled = true; EndTurnButton.IsEnabled = false; RerollButton.IsVisible = false;
                            DisableMarket();
                        }
                        else
                        {
                            StatusLabel.Text = msg.HasBoughtThisTurn ? "Нажмите «Завершить ход»." : "Купите карту, постройте здание или завершите ход.";
                            RollButton.IsEnabled = false; EndTurnButton.IsEnabled = true;

                            RerollButton.IsVisible = msg.CanReroll;
                            RerollButton.IsEnabled = msg.CanReroll;

                            foreach (var child in MarketLayout.Children)
                            {
                                if (child is Border border && border.BindingContext is GameCard card)
                                {
                                    border.IsEnabled = (current.Coins >= card.Cost && card.Remaining > 0 && !msg.HasBoughtThisTurn);
                                    border.Opacity = border.IsEnabled ? 1 : 0.5;
                                }
                            }
                        }
                    }
                    else
                    {
                        StatusLabel.Text = $"Ждем хода: {current.Name}";
                        RollButton.IsEnabled = false; EndTurnButton.IsEnabled = false; RerollButton.IsVisible = false;
                        DisableMarket();
                    }
                }

                UpdateActionButtonsLayout();

                if (!string.IsNullOrEmpty(msg.Notification))
                {
                    await DisplayAlert("Событие", msg.Notification, "ОК");
                }

                HandlePendingChoice(msg.PendingChoice);
            }
        });
    }

    private async void HandlePendingChoice(PendingChoice? pending)
    {
        if (pending == null)
        {
            if (TargetChoiceOverlay.IsVisible) { await TargetChoiceOverlay.FadeTo(0, 150); TargetChoiceOverlay.IsVisible = false; }
            if (CardExchangeOverlay.IsVisible) { await CardExchangeOverlay.FadeTo(0, 150); CardExchangeOverlay.IsVisible = false; }
            if (CardSelectOverlay.IsVisible) { await CardSelectOverlay.FadeTo(0, 150); CardSelectOverlay.IsVisible = false; }
            _currentPendingChoiceId = null;
            return;
        }

        if (_currentPendingChoiceId == pending.Id) return;

        if (pending.OwnerPlayerId != MyPlayerId)
        {
            if (TargetChoiceOverlay.IsVisible) TargetChoiceOverlay.IsVisible = false;
            if (CardExchangeOverlay.IsVisible) CardExchangeOverlay.IsVisible = false;
            if (CardSelectOverlay.IsVisible) CardSelectOverlay.IsVisible = false;
            _currentPendingChoiceId = null;
            return;
        }

        if (pending.Type == "exchange_cards")
        {
            _currentPendingChoiceId = pending.Id;
            ExchangeTitle.Text = pending.CardTitle;
            ExchangeDescription.Text = pending.Description;
            MyCardsForExchange.Children.Clear();
            TheirCardsForExchange.Children.Clear();
            _selectedMyCardId = null;
            _selectedTheirCardId = null;
            ConfirmExchangeButton.IsEnabled = false;

            foreach (var card in pending.MyTradableCards)
            {
                var btn = new Button
                {
                    Text = card.Title,
                    BackgroundColor = Color.FromArgb("#f0f4f8"),
                    TextColor = Color.FromArgb("#1a3b5c"),
                    CornerRadius = 10,
                    HeightRequest = 50,
                    FontSize = 14,
                    Padding = 5
                };
                string cardId = card.Id;
                btn.Clicked += (s, e) =>
                {
                    _selectedMyCardId = cardId;
                    HighlightSelected(MyCardsForExchange, btn);
                    ConfirmExchangeButton.IsEnabled = _selectedMyCardId != null && _selectedTheirCardId != null;
                };
                MyCardsForExchange.Children.Add(btn);
            }

            foreach (var card in pending.TargetTradableCards)
            {
                var btn = new Button
                {
                    Text = card.Title,
                    BackgroundColor = Color.FromArgb("#f0f4f8"),
                    TextColor = Color.FromArgb("#1a3b5c"),
                    CornerRadius = 10,
                    HeightRequest = 50,
                    FontSize = 14,
                    Padding = 5
                };
                string cardId = card.Id;
                btn.Clicked += (s, e) =>
                {
                    _selectedTheirCardId = cardId;
                    HighlightSelected(TheirCardsForExchange, btn);
                    ConfirmExchangeButton.IsEnabled = _selectedMyCardId != null && _selectedTheirCardId != null;
                };
                TheirCardsForExchange.Children.Add(btn);
            }

            CardExchangeOverlay.Opacity = 0;
            CardExchangeOverlay.IsVisible = true;
            await CardExchangeOverlay.FadeTo(1, 200, Easing.CubicOut);
            return;
        }

        if (pending.Type == "repair" || pending.Type == "conference")
        {
            _currentPendingChoiceId = pending.Id;
            CardSelectTitle.Text = pending.CardTitle;
            CardSelectDescription.Text = pending.Description;
            CardSelectButtons.Children.Clear();

            for (int i = 0; i < pending.SelectableCardIds.Count; i++)
            {
                string cardId = pending.SelectableCardIds[i];
                string cardTitle = pending.SelectableCardTitles[i];

                var btn = new Button
                {
                    Text = cardTitle,
                    BackgroundColor = Color.FromArgb("#f0f4f8"),
                    TextColor = Color.FromArgb("#1a3b5c"),
                    CornerRadius = 12,
                    HeightRequest = 55,
                    FontAttributes = FontAttributes.Bold,
                    FontSize = 16
                };

                btn.Clicked += async (s, e) =>
                {
                    foreach (var child in CardSelectButtons.Children)
                        if (child is Button b) b.IsEnabled = false;

                    await _client.SendActionAsync("ChooseCardType", cardId);
                    await CardSelectOverlay.FadeTo(0, 150);
                    CardSelectOverlay.IsVisible = false;
                    _currentPendingChoiceId = null;
                };

                CardSelectButtons.Children.Add(btn);
            }

            CardSelectOverlay.Opacity = 0;
            CardSelectOverlay.IsVisible = true;
            await CardSelectOverlay.FadeTo(1, 200, Easing.CubicOut);
            return;
        }

        _currentPendingChoiceId = pending.Id;

        TargetChoiceTitle.Text = pending.CardTitle;
        TargetChoiceDescription.Text = pending.Description;
        TargetChoiceButtons.Children.Clear();

        foreach (var targetId in pending.ValidTargetIds)
        {
            var vm = Players.FirstOrDefault(p => p.Player.Id == targetId);
            if (vm == null) continue;

            string label = pending.Type == "steal"
                ? $"{vm.Name} — {vm.Coins} монет"
                : vm.Name;

            var btn = new Button
            {
                Text = label,
                BackgroundColor = Color.FromArgb(string.IsNullOrEmpty(vm.Color) ? "#4d96ff" : vm.Color),
                TextColor = Colors.White,
                CornerRadius = 12,
                HeightRequest = 55,
                FontAttributes = FontAttributes.Bold,
                FontSize = 16
            };

            string capturedId = targetId;
            btn.Clicked += async (s, e) =>
            {
                foreach (var child in TargetChoiceButtons.Children)
                    if (child is Button b) b.IsEnabled = false;

                await _client.SendActionAsync("ChooseTarget", capturedId);
            };

            TargetChoiceButtons.Children.Add(btn);
        }

        TargetChoiceOverlay.Opacity = 0;
        TargetChoiceOverlay.IsVisible = true;
        await TargetChoiceOverlay.FadeTo(1, 200, Easing.CubicOut);
    }

    private void HighlightSelected(VerticalStackLayout container, Button selected)
    {
        foreach (var child in container.Children)
        {
            if (child is Button b)
            {
                b.BackgroundColor = Color.FromArgb("#f0f4f8");
                b.TextColor = Color.FromArgb("#1a3b5c");
            }
        }
        selected.BackgroundColor = Color.FromArgb("#4d96ff");
        selected.TextColor = Colors.White;
    }

    private async void ConfirmExchange_Clicked(object sender, EventArgs e)
    {
        if (_selectedMyCardId == null || _selectedTheirCardId == null) return;

        ConfirmExchangeButton.IsEnabled = false;
        await _client.SendActionAsync("ChooseTargetCard", $"{_selectedMyCardId}:{_selectedTheirCardId}");

        await CardExchangeOverlay.FadeTo(0, 150);
        CardExchangeOverlay.IsVisible = false;
        _currentPendingChoiceId = null;
    }

    private async Task PlayFireworksAsync(AbsoluteLayout container)
    {
        var random = new Random();
        var colors = new[] { "#ff6b6b", "#4d96ff", "#fcd849", "#6bcb77", "#b28dff" };

        for (int i = 0; i < 30; i++)
        {
            var particle = new BoxView { Color = Color.FromArgb(colors[random.Next(colors.Length)]), WidthRequest = 12, HeightRequest = 12, CornerRadius = 6 };
            AbsoluteLayout.SetLayoutBounds(particle, new Rect(0.5, 0.5, AbsoluteLayout.AutoSize, AbsoluteLayout.AutoSize));
            AbsoluteLayout.SetLayoutFlags(particle, AbsoluteLayoutFlags.PositionProportional);
            container.Children.Add(particle);

            var x = (random.NextDouble() - 0.5) * 600;
            var y = (random.NextDouble() - 0.5) * 600;

            _ = Task.Run(async () =>
            {
                await Task.WhenAll(particle.TranslateTo(x, y, 1200, Easing.CubicOut), particle.FadeTo(0, 1200, Easing.CubicIn));
                MainThread.BeginInvokeOnMainThread(() => container.Children.Remove(particle));
            });
            await Task.Delay(50);
        }
    }

    private void UpdateMarketUI()
    {
        if (MarketLayout.Children.Count == 0)
        {
            foreach (var card in _currentMarketCards)
            {
                var border = new Border { StrokeShape = new RoundRectangle { CornerRadius = 12 }, BackgroundColor = Colors.White, WidthRequest = 160, HeightRequest = 280, Margin = new Thickness(5), StrokeThickness = 2, Stroke = new SolidColorBrush(Color.FromArgb("#dae5f0")) };
                border.BindingContext = card;
                var stack = new VerticalStackLayout { Padding = new Thickness(10), Spacing = 0 };

                var img = new Image { Source = card.ImagePath, HeightRequest = 130, Aspect = Aspect.AspectFit, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0, 0, 0, 5) };
                var titleLbl = new Label { Text = card.Title, TextColor = Color.FromArgb("#1a3b5c"), FontAttributes = FontAttributes.Bold, FontSize = 14, HorizontalTextAlignment = TextAlignment.Center, MaxLines = 2, LineBreakMode = LineBreakMode.TailTruncation };
                var costLayout = new HorizontalStackLayout { HorizontalOptions = LayoutOptions.Center, Spacing = 4, Margin = new Thickness(0, 2, 0, 0) };
                var coinImg = new Image { Source = "goldcoin.png", WidthRequest = 16, HeightRequest = 16 };
                var costLbl = new Label { Text = card.Cost.ToString(), TextColor = Color.FromArgb("#5c7c9c"), FontAttributes = FontAttributes.Bold, FontSize = 15, VerticalOptions = LayoutOptions.Center };
                costLayout.Children.Add(coinImg);
                costLayout.Children.Add(costLbl);

                var remLbl = new Label { Text = $"Осталось: {card.Remaining}", TextColor = Color.FromArgb("#a0b3c6"), FontSize = 11, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0, 2, 0, 0) };
                _marketRemainingLabels[card.Id] = remLbl;

                stack.Children.Add(img);
                stack.Children.Add(titleLbl);
                stack.Children.Add(costLayout);
                stack.Children.Add(remLbl);
                border.Content = stack;

                var tap = new TapGestureRecognizer();
                tap.Tapped += (s, e) => ShowCardEffect(card, true, true);
                border.GestureRecognizers.Add(tap);
                MarketLayout.Children.Add(border);
            }
        }
        else
        {
            foreach (var card in _currentMarketCards)
            {
                if (_marketRemainingLabels.TryGetValue(card.Id, out var lbl)) lbl.Text = $"Осталось: {card.Remaining}";
            }
        }
    }

    private void UpdateMyCardsUI()
    {
        MyLandmarksLayout.Children.Clear();
        MyBusinessesLayout.Children.Clear();
        var me = Players.FirstOrDefault(p => p.Name == _myName)?.Player;

        if (me != null)
        {
            foreach (var cardId in me.OwnedCardIds)
            {
                var card = _currentMarketCards.FirstOrDefault(c => c.Id == cardId) ?? GetLandmarkById(cardId);
                if (card == null) continue;

                bool isBuilt = !me.ClosedCards.Contains(cardId);
                bool isLandmark = card.Type == CardType.Orange;
                string imageSource = card.ImagePath;
                if (isLandmark && !isBuilt) imageSource = card.ImagePath.Replace(".png", "_return.png");

                var border = new Border { StrokeShape = new RoundRectangle { CornerRadius = 8 }, StrokeThickness = 2, Stroke = new SolidColorBrush(Color.FromArgb("#dae5f0")), BackgroundColor = Colors.White, Padding = 2, Margin = new Thickness(2), WidthRequest = 70, HeightRequest = 105 };
                var img = new Image { Source = imageSource, Aspect = Aspect.AspectFit, HeightRequest = 95 };
                border.Content = img;

                var tap = new TapGestureRecognizer();
                tap.Tapped += (s, e) => ShowCardEffect(card, false, isBuilt);
                border.GestureRecognizers.Add(tap);

                if (isLandmark) MyLandmarksLayout.Children.Add(border);
                else MyBusinessesLayout.Children.Add(border);
            }
        }
    }

    private GameCard? GetLandmarkById(string id)
    {
        var mockData = new Dictionary<string, GameCard>
        {
            { "station", new GameCard { Id = "station", Title = "Вокзал", Type = CardType.Orange, Cost = 4, ImagePath = "station.png", Description = "Активация в свой ход. Можно бросать 2 кубика вместо 1." } },
            { "mall", new GameCard { Id = "mall", Title = "Торговый центр", Type = CardType.Orange, Cost = 10, ImagePath = "center.png", Description = "Активация в ход любого игрока. Каждое ваше предприятие (с иконками чашки и магазина) приносит на 1 монету больше." } },
            { "tower", new GameCard { Id = "tower", Title = "Телебашня", Type = CardType.Orange, Cost = 16, ImagePath = "tower.png", Description = "Активация в свой ход. Если на кубиках выпал дубль, сделайте еще 1 ход." } },
            { "amusement", new GameCard { Id = "amusement", Title = "Парк развлечений", Type = CardType.Orange, Cost = 22, ImagePath = "entertainment_park.png", Description = "Активация в свой ход. Можете 1 раз перебросить свои кубики." } }
        };
        return mockData.ContainsKey(id) ? mockData[id] : null;
    }

    private void Player_Tapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is PlayerViewModel pvm) ShowPlayerCards(pvm.Player);
    }

    private void ShowPlayerCards(Player player)
    {
        PlayerCardsTitle.Text = $"Карты: {player.Name}";
        PlayerCardsList.Children.Clear();

        if (player.OwnedCardIds.Count == 0) PlayerCardsList.Children.Add(new Label { Text = "Нет карт", TextColor = Colors.Gray, HorizontalOptions = LayoutOptions.Center });
        else
        {
            foreach (var cardId in player.OwnedCardIds)
            {
                var card = _currentMarketCards.FirstOrDefault(c => c.Id == cardId) ?? GetLandmarkById(cardId);
                if (card != null)
                {
                    bool isBuilt = !player.ClosedCards.Contains(cardId);
                    string imageSource = (card.Type == CardType.Orange && !isBuilt) ? card.ImagePath.Replace(".png", "_return.png") : card.ImagePath;
                    var img = new Image { Source = imageSource, WidthRequest = 90, HeightRequest = 120, Aspect = Aspect.AspectFit, Margin = new Thickness(5) };
                    var tap = new TapGestureRecognizer();
                    tap.Tapped += (s, e) => ShowCardEffect(card, false, isBuilt);
                    img.GestureRecognizers.Add(tap);
                    PlayerCardsList.Children.Add(img);
                }
            }
        }
        PlayerCardsOverlay.IsVisible = true;
    }

    private async void ShowCardEffect(GameCard card, bool isMarket, bool isBuilt)
    {
        EffectCardTitle.Text = card.Title;
        EffectCardDescription.Text = card.Description;

        _selectedCard = card;
        _isSelectedCardMarket = isMarket;

        EffectCardImage.Source = (!isBuilt && !isMarket) ? card.ImagePath.Replace(".png", "_return.png") : card.ImagePath;

        var me = Players.FirstOrDefault(p => p.Name == _myName)?.Player;
        var current = Players.FirstOrDefault(p => p.IsCurrentTurn)?.Player;
        bool hasBoughtThisTurn = current != null && current.Id == me?.Id && _lastProcessedDiceResult != -1 && (current.Coins != (me?.Coins ?? 0));

        if (isMarket)
        {
            bool canBuy = (_isMyTurn && me != null && me.Coins >= card.Cost && card.Remaining > 0 && !hasBoughtThisTurn);
            BuyFromEffectButton.IsVisible = true;
            BuyFromEffectButton.IsEnabled = canBuy;
            BuyFromEffectButton.Text = canBuy ? $"Купить за {card.Cost}" : "Недоступно";
            BuyFromEffectButton.BackgroundColor = canBuy ? Color.FromArgb("#6bcb77") : Color.FromArgb("#a0b3c6");
        }
        else if (me != null && !isBuilt)
        {
            bool canBuild = (_isMyTurn && me.Coins >= card.Cost && !hasBoughtThisTurn);
            BuyFromEffectButton.IsVisible = true;
            BuyFromEffectButton.IsEnabled = canBuild;
            BuyFromEffectButton.Text = canBuild ? $"Построить за {card.Cost}" : "Недоступно";
            BuyFromEffectButton.BackgroundColor = canBuild ? Color.FromArgb("#6bcb77") : Color.FromArgb("#a0b3c6");
        }
        else BuyFromEffectButton.IsVisible = false;

        CardEffectOverlay.Opacity = 0;
        CardEffectContent.Scale = 0.8;
        CardEffectOverlay.IsVisible = true;
        await Task.WhenAll(CardEffectOverlay.FadeTo(1, 200, Easing.CubicOut), CardEffectContent.ScaleTo(1, 200, Easing.SpringOut));
    }

    private async void BuyFromEffect_Clicked(object sender, EventArgs e)
    {
        if (_selectedCard != null && _isMyTurn)
        {
            if (_isSelectedCardMarket) await _client.SendBuyCardAsync(_selectedCard.Id);
            else await _client.SendBuildLandmarkAsync(_selectedCard.Id);
            await CardEffectOverlay.FadeTo(0, 150, Easing.CubicIn);
            CardEffectOverlay.IsVisible = false;
        }
    }

    private async void CloseCardEffect_Clicked(object sender, EventArgs e) { await CardEffectOverlay.FadeTo(0, 150, Easing.CubicIn); CardEffectOverlay.IsVisible = false; }
    private void ClosePlayerCards_Clicked(object sender, EventArgs e) => PlayerCardsOverlay.IsVisible = false;

    private void DisableMarket()
    {
        foreach (var child in MarketLayout.Children)
        {
            if (child is Border b) { b.IsEnabled = false; b.Opacity = 0.5; }
        }
    }

    private void CloseWinOverlay_Clicked(object sender, EventArgs e) { WinOverlay.IsVisible = false; ExitButton_Clicked(sender, e); }
    private void CloseLoseOverlay_Clicked(object sender, EventArgs e) { LoseOverlay.IsVisible = false; ExitButton_Clicked(sender, e); }
}

public class PlayerViewModel : INotifyPropertyChanged
{
    public Player Player { get; set; } = null!;
    public string Name => Player.Name;
    public string Email => Player.Email;
    public string Color => Player.Color;
    public int Coins => Player.Coins;
    public int OwnedCardCount => Player.OwnedCardIds.Count;
    public string TurnText { get; set; } = string.Empty;

    private bool _isCurrentTurn;
    public bool IsCurrentTurn
    {
        get => _isCurrentTurn;
        set { _isCurrentTurn = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCurrentTurn))); }
    }

    private string _coinPopupText = string.Empty;
    public string CoinPopupText
    {
        get => _coinPopupText;
        set { _coinPopupText = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoinPopupText))); }
    }

    private bool _isCoinPopupVisible;
    public bool IsCoinPopupVisible
    {
        get => _isCoinPopupVisible;
        set { _isCoinPopupVisible = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCoinPopupVisible))); }
    }

    private Color _coinPopupColor = Colors.Gold;
    public Color CoinPopupColor
    {
        get => _coinPopupColor;
        set { _coinPopupColor = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoinPopupColor))); }
    }

    private double _coinPopupTranslationY;
    public double CoinPopupTranslationY
    {
        get => _coinPopupTranslationY;
        set { _coinPopupTranslationY = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoinPopupTranslationY))); }
    }

    private double _coinPopupOpacity = 1;
    public double CoinPopupOpacity
    {
        get => _coinPopupOpacity;
        set { _coinPopupOpacity = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoinPopupOpacity))); }
    }

    public void RefreshData()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Coins)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OwnedCardCount)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TurnText)));
    }

    public async void ShowCoinPopup(int delta)
    {
        if (delta == 0) return;

        CoinPopupText = delta > 0 ? $"+{delta}" : $"{delta}";
        CoinPopupColor = delta > 0
            ? Microsoft.Maui.Graphics.Color.FromArgb("#fcd849")
            : Microsoft.Maui.Graphics.Color.FromArgb("#ff6b6b");
        CoinPopupTranslationY = 0;
        CoinPopupOpacity = 1;
        IsCoinPopupVisible = true;

        await Task.Delay(20);

        var steps = 30;
        for (int i = 1; i <= steps; i++)
        {
            CoinPopupTranslationY = -30.0 * i / steps;
            CoinPopupOpacity = 1.0 - (double)i / steps;
            await Task.Delay(20);
        }

        IsCoinPopupVisible = false;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}