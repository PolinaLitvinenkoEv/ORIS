using DotAndGame.Shared;

namespace DotAndGame.Server
{
    public class GameState
    {
        private readonly object _lock = new object();
        private readonly List<Player> _players = new();
        private readonly string[] _colors = { "#E74C3C", "#3498DB", "#2ECC71", "#9B59B6" };
        private int _colorIndex = 0;

        private readonly Queue<PendingChoice> _pendingChoices = new();
        private bool _pendingExtraTurn = false;

        public int CurrentPlayerIndex { get; private set; } = 0;
        public int LastDiceResult { get; private set; } = 0;
        public int LastDiceCount { get; private set; } = 1;
        public bool IsGameOver { get; private set; } = false;
        public string? WinnerName { get; private set; }
        public bool HasRolledThisTurn { get; private set; } = false;
        public bool HasBoughtThisTurn { get; private set; } = false;
        public bool CanReroll { get; private set; } = false;
        public bool HasRerolledThisTurn { get; private set; } = false;
        public bool HasContributedToVentureFundThisTurn { get; private set; } = false;
        public string? LastNotification { get; private set; } = null;
        public int PlayersCount => _players.Count;

        private static bool IsBuilt(Player p, string cardId) =>
            p.OwnedCardIds.Contains(cardId) && !p.ClosedCards.Contains(cardId);

        public bool TryAddPlayer(Player player)
        {
            lock (_lock)
            {
                if (_players.Count >= 4) return false;
                if (_players.Any(p => p.Name.Equals(player.Name, StringComparison.OrdinalIgnoreCase)))
                    return false;

                player.Color = _colors[_colorIndex++ % _colors.Length];
                player.Coins = 3;

                player.OwnedCardIds.Add("wheat");
                player.OwnedCardIds.Add("bakery");
                player.OwnedCardIds.Add("station");
                player.OwnedCardIds.Add("mall");
                player.OwnedCardIds.Add("amusement");
                player.OwnedCardIds.Add("tower");

                player.ClosedCards.Add("station");
                player.ClosedCards.Add("mall");
                player.ClosedCards.Add("amusement");
                player.ClosedCards.Add("tower");

                _players.Add(player);
                return true;
            }
        }

        public void RemovePlayer(string id)
        {
            lock (_lock)
            {
                var p = _players.FirstOrDefault(x => x.Id == id);
                if (p != null) _players.Remove(p);
                ResetGame();
            }
        }

        public GameMessage ProcessAction(string playerId, ActionType action, string? targetId = null)
        {
            lock (_lock)
            {
                if (IsGameOver || _players.Count < 4) return GetFullState();
                var currentPlayer = _players[CurrentPlayerIndex];
                if (currentPlayer.Id != playerId) return GetFullState();

                if (_pendingChoices.Count > 0 &&
                    action != ActionType.ChooseTarget &&
                    action != ActionType.ChooseTargetCard &&
                    action != ActionType.ChooseCardType)
                    return GetFullState();

                if (action == ActionType.ChooseTarget)
                {
                    if (targetId == null || _pendingChoices.Count == 0) return GetFullState();
                    var pending = _pendingChoices.Peek();
                    if (pending.OwnerPlayerId != playerId) return GetFullState();
                    if (!pending.ValidTargetIds.Contains(targetId)) return GetFullState();

                    var target = _players.FirstOrDefault(p => p.Id == targetId);
                    if (target == null)
                    {
                        _pendingChoices.Dequeue();
                        return GetFullState();
                    }

                    if (pending.Type == "steal")
                    {
                        int take = Math.Min(target.Coins, pending.Amount);
                        target.Coins -= take;
                        currentPlayer.Coins += take;
                        LastNotification = $"{currentPlayer.Name} использовал карту '{pending.CardTitle}' и забрал {take} монет у игрока {target.Name}.";
                        _pendingChoices.Dequeue();
                    }
                    else if (pending.Type == "exchange")
                    {
                        pending.SelectedTargetId = targetId;

                        var myTradable = currentPlayer.OwnedCardIds
                            .Where(id => CardRepository.AllCards[id].Type != CardType.Purple &&
                                         CardRepository.AllCards[id].Type != CardType.Orange)
                            .Select(id => CardRepository.AllCards[id])
                            .ToList();

                        var targetTradable = target.OwnedCardIds
                            .Where(id => CardRepository.AllCards[id].Type != CardType.Purple &&
                                         CardRepository.AllCards[id].Type != CardType.Orange)
                            .Select(id => CardRepository.AllCards[id])
                            .ToList();

                        _pendingChoices.Dequeue();
                        _pendingChoices.Enqueue(new PendingChoice
                        {
                            Id = Guid.NewGuid().ToString(),
                            Type = "exchange_cards",
                            CardId = "business_center",
                            CardTitle = "Бизнес центр",
                            Description = "Выберите карту, которую отдадите, и карту, которую заберёте:",
                            OwnerPlayerId = currentPlayer.Id,
                            SelectedTargetId = targetId,
                            MyTradableCards = myTradable,
                            TargetTradableCards = targetTradable
                        });
                    }
                    else if (pending.Type == "transport")
                    {
                        var giveCard = currentPlayer.OwnedCardIds.FirstOrDefault(id =>
                            CardRepository.AllCards[id].Type != CardType.Purple &&
                            CardRepository.AllCards[id].Type != CardType.Orange);

                        if (giveCard != null)
                        {
                            currentPlayer.OwnedCardIds.Remove(giveCard);
                            target.OwnedCardIds.Add(giveCard);
                            currentPlayer.Coins += 4;
                            LastNotification = $"{currentPlayer.Name} передал карту игроку {target.Name} и получил 4 монеты (Транспортная компания).";
                        }
                        _pendingChoices.Dequeue();
                    }

                    if (_pendingChoices.Count == 0 && _pendingExtraTurn)
                    {
                        _pendingExtraTurn = false;
                        HasRolledThisTurn = false;
                        CanReroll = false;
                        HasRerolledThisTurn = false;
                    }
                    return GetFullState();
                }

                if (action == ActionType.ChooseTargetCard)
                {
                    if (targetId == null || _pendingChoices.Count == 0) return GetFullState();
                    var pending = _pendingChoices.Peek();
                    if (pending.OwnerPlayerId != playerId) return GetFullState();
                    if (pending.Type != "exchange_cards") return GetFullState();

                    var parts = targetId.Split(':');
                    if (parts.Length != 2) return GetFullState();

                    string myCardId = parts[0];
                    string theirCardId = parts[1];

                    var target = _players.FirstOrDefault(p => p.Id == pending.SelectedTargetId);
                    if (target == null) return GetFullState();

                    if (!currentPlayer.OwnedCardIds.Contains(myCardId) || !target.OwnedCardIds.Contains(theirCardId))
                        return GetFullState();

                    currentPlayer.OwnedCardIds.Remove(myCardId);
                    target.OwnedCardIds.Remove(theirCardId);
                    currentPlayer.OwnedCardIds.Add(theirCardId);
                    target.OwnedCardIds.Add(myCardId);

                    var card1 = CardRepository.AllCards[myCardId].Title;
                    var card2 = CardRepository.AllCards[theirCardId].Title;
                    LastNotification = $"{currentPlayer.Name} обменял {card1} на {card2} с игроком {target.Name}.";

                    _pendingChoices.Dequeue();

                    if (_pendingChoices.Count == 0 && _pendingExtraTurn)
                    {
                        _pendingExtraTurn = false;
                        HasRolledThisTurn = false;
                        CanReroll = false;
                        HasRerolledThisTurn = false;
                    }
                    return GetFullState();
                }

                if (action == ActionType.ChooseCardType)
                {
                    if (targetId == null || _pendingChoices.Count == 0) return GetFullState();
                    var pending = _pendingChoices.Peek();
                    if (pending.OwnerPlayerId != playerId) return GetFullState();
                    if (pending.Type != "repair" && pending.Type != "conference") return GetFullState();

                    if (!pending.SelectableCardIds.Contains(targetId)) return GetFullState();

                    if (pending.Type == "repair")
                    {
                        foreach (var p in _players)
                        {
                            if (p.OwnedCardIds.Contains(targetId) && !p.ClosedCards.Contains(targetId))
                            {
                                p.ClosedCards.Add(targetId);
                                currentPlayer.Coins += 1;
                            }
                        }
                        var cardTitle = CardRepository.AllCards[targetId].Title;
                        LastNotification = $"{currentPlayer.Name} активировал Компанию по ремонту и закрыл все '{cardTitle}'.";
                    }
                    else if (pending.Type == "conference")
                    {
                        var selectedCard = CardRepository.AllCards[targetId];
                        var sameTypeCards = currentPlayer.OwnedCardIds
                            .Where(id => id != targetId &&
                                         CardRepository.AllCards[id].Type == selectedCard.Type &&
                                         !currentPlayer.ClosedCards.Contains(id))
                            .ToList();

                        int totalBonus = selectedCard.EffectValue;
                        foreach (var cid in sameTypeCards)
                        {
                            var c = CardRepository.AllCards[cid];
                            if (c.EffectValue > 0) totalBonus += c.EffectValue;
                        }
                        currentPlayer.Coins += totalBonus;

                        LastNotification = $"{currentPlayer.Name} активировал Конференц-центр и все карты типа '{selectedCard.Title}' (бонус {totalBonus}).";
                    }

                    _pendingChoices.Dequeue();

                    if (_pendingChoices.Count == 0 && _pendingExtraTurn)
                    {
                        _pendingExtraTurn = false;
                        HasRolledThisTurn = false;
                        CanReroll = false;
                        HasRerolledThisTurn = false;
                    }
                    return GetFullState();
                }

                if (action == ActionType.RollDice)
                {
                    if (HasRolledThisTurn) return GetFullState();

                    int diceCount = 1;
                    if (targetId == "2" && IsBuilt(currentPlayer, "station"))
                        diceCount = 2;

                    ExecuteRoll(currentPlayer, diceCount);
                    CanReroll = IsBuilt(currentPlayer, "amusement");
                }
                else if (action == ActionType.RerollDice)
                {
                    if (!HasRolledThisTurn || !CanReroll || HasRerolledThisTurn) return GetFullState();
                    CanReroll = false;
                    HasRerolledThisTurn = true;
                    ExecuteRoll(currentPlayer, LastDiceCount);
                }
                else if (action == ActionType.ContributeVentureFund)
                {
                    if (HasContributedToVentureFundThisTurn) return GetFullState();
                    if (!IsBuilt(currentPlayer, "venture_fund")) return GetFullState();
                    if (currentPlayer.Coins < 1) return GetFullState();

                    currentPlayer.Coins -= 1;
                    currentPlayer.VentureFundCoins += 1;
                    HasContributedToVentureFundThisTurn = true;
                    LastNotification = $"{currentPlayer.Name} положил 1 монету на Венчурный фонд.";
                }
                else if (action == ActionType.EndTurn)
                {
                    if (!HasRolledThisTurn) return GetFullState();
                    EndTurn();
                }
                else if (action == ActionType.BuildLandmark && targetId != null)
                {
                    if (!HasRolledThisTurn || HasBoughtThisTurn) return GetFullState();
                    var card = CardRepository.AllCards.GetValueOrDefault(targetId);
                    if (card != null && currentPlayer.ClosedCards.Contains(card.Id) && currentPlayer.Coins >= card.Cost)
                    {
                        currentPlayer.Coins -= card.Cost;
                        currentPlayer.ClosedCards.Remove(card.Id);
                        HasBoughtThisTurn = true;

                        int closedLandmarks = currentPlayer.ClosedCards.Count(id => CardRepository.AllCards[id].Type == CardType.Orange);
                        if (closedLandmarks == 0)
                        {
                            IsGameOver = true;
                            WinnerName = currentPlayer.Name;
                        }
                    }
                }
                else if (action == ActionType.BuyCard && targetId != null)
                {
                    if (!HasRolledThisTurn || HasBoughtThisTurn) return GetFullState();
                    var card = CardRepository.AllCards.GetValueOrDefault(targetId);
                    if (card != null && card.Remaining > 0 && currentPlayer.Coins >= card.Cost)
                    {
                        currentPlayer.Coins -= card.Cost;
                        currentPlayer.OwnedCardIds.Add(card.Id);
                        card.Remaining--;

                        if (card.Id == "credit_bureau") currentPlayer.Coins += 5;

                        if (card.Id == "transport_company")
                        {
                            var targets = _players
                                .Where(p => p.Id != playerId && p.OwnedCardIds.Count > 0)
                                .ToList();
                            if (targets.Count > 0)
                            {
                                _pendingChoices.Enqueue(new PendingChoice
                                {
                                    Id = Guid.NewGuid().ToString(),
                                    Type = "transport",
                                    CardId = "transport_company",
                                    CardTitle = "Транспортная компания",
                                    Description = "Выберите игрока, которому отдадите одну свою карту (получите 4 монеты):",
                                    OwnerPlayerId = currentPlayer.Id,
                                    ValidTargetIds = targets.Select(p => p.Id).ToList()
                                });
                                LastNotification = $"{currentPlayer.Name} купил Транспортную компанию и выбирает, кому отдать карту.";
                            }
                        }

                        HasBoughtThisTurn = true;
                    }
                }
                return GetFullState();
            }
        }

        private static bool IsCardActivated(GameCard card, int dice)
        {
            return card.Id switch
            {
                "corn" => dice == 3 || dice == 4,
                "bakery" => dice == 2 || dice == 3,
                "restaurant" or "snack_bar" => dice == 9 || dice == 10,
                "vegetable_market" => dice == 11 || dice == 12,
                "tax" => dice == 8 || dice == 9,
                "park" => dice >= 11 && dice <= 13,
                _ => card.DiceNumber == 0 || card.DiceNumber == dice
            };
        }

        private void ExecuteRoll(Player currentPlayer, int diceCount)
        {
            LastDiceCount = diceCount;
            Random rnd = new Random();
            int d1 = rnd.Next(1, 7);
            int d2 = (diceCount == 2) ? rnd.Next(1, 7) : 0;
            LastDiceResult = d1 + d2;

            bool isDouble = (d1 == d2 && d2 > 0);
            bool hasExtraTurn = false;

            if (isDouble)
            {
                if (IsBuilt(currentPlayer, "tower")) hasExtraTurn = true;
            }

            foreach (var player in _players)
            {
                int playerLandmarks = 4 - player.ClosedCards.Count(id => CardRepository.AllCards[id].Type == CardType.Orange);
                bool playerHasMall = IsBuilt(player, "mall");

                foreach (var cardId in player.OwnedCardIds)
                {
                    if (player.ClosedCards.Contains(cardId)) continue;
                    var card = CardRepository.AllCards.GetValueOrDefault(cardId);
                    if (card == null || !IsCardActivated(card, LastDiceResult)) continue;

                    if (card.Id == "corn" && playerLandmarks > 1) continue;
                    if (card.Id == "department_store" && playerLandmarks > 1) continue;

                    int bonus;
                    switch (card.Id)
                    {
                        case "cheese_factory": bonus = 3 * player.OwnedCardIds.Count(id => id == "farm"); break;
                        case "furniture_factory": bonus = 3 * player.OwnedCardIds.Count(id => id == "reserve"); break;
                        case "winery": bonus = 6 * player.OwnedCardIds.Count(id => id == "vineyard"); break;
                        case "flower_shop": bonus = player.OwnedCardIds.Count(id => id == "bloom"); break;
                        case "beverage_factory": bonus = player.OwnedCardIds.Count(id => id != card.Id && CardRepository.AllCards[id].IconType == "cup"); break;
                        case "grocery_warehouse": bonus = 2 * player.OwnedCardIds.Count(id => id != card.Id && CardRepository.AllCards[id].IconType == "cow"); break;
                        case "vegetable_market": bonus = 2 * player.OwnedCardIds.Count(id => id != card.Id && CardRepository.AllCards[id].IconType == "wheat"); break;
                        case "credit_bureau":
                        case "demolition_company":
                        case "transport_company":
                            bonus = 0; break;
                        default: bonus = card.EffectValue; break;
                    }

                    if (playerHasMall && (card.IconType == "cup" || card.IconType == "shop"))
                        bonus += 1;

                    if (card.Type == CardType.Blue)
                    {
                        player.Coins += bonus;
                    }
                    else if (card.Type == CardType.Green && player.Id == currentPlayer.Id)
                    {
                        if (card.Id == "credit_bureau")
                        {
                            if (LastDiceResult == 5 || LastDiceResult == 6)
                                player.Coins = Math.Max(0, player.Coins - 2);
                        }
                        else if (card.Id == "demolition_company")
                        {
                            var ownOpen = player.OwnedCardIds.FirstOrDefault(id =>
                                CardRepository.AllCards[id].Type == CardType.Orange && !player.ClosedCards.Contains(id));
                            if (ownOpen != null)
                            {
                                player.ClosedCards.Add(ownOpen);
                                player.Coins += 8;
                            }
                        }
                        else if (card.Id == "transport_company")
                        {
                        }
                        else
                        {
                            player.Coins += bonus;
                            if (card.Id == "winery") player.ClosedCards.Add(cardId);
                        }
                    }
                }
            }

            foreach (var player in _players)
            {
                if (player.Id == currentPlayer.Id) continue;
                int landmarks = 4 - player.ClosedCards.Count(id => CardRepository.AllCards[id].Type == CardType.Orange);

                foreach (var cardId in player.OwnedCardIds)
                {
                    if (player.ClosedCards.Contains(cardId)) continue;
                    var card = CardRepository.AllCards.GetValueOrDefault(cardId);
                    if (card == null || card.Type != CardType.Red || !IsCardActivated(card, LastDiceResult)) continue;

                    if (card.Id == "restaurant" && landmarks < 2) continue;
                    if (card.Id == "elite_bar" && landmarks < 3) continue;

                    int stolen = Math.Min(currentPlayer.Coins, card.EffectValue);
                    currentPlayer.Coins -= stolen;
                    player.Coins += stolen;
                }
            }

            foreach (var cardId in currentPlayer.OwnedCardIds)
            {
                if (currentPlayer.ClosedCards.Contains(cardId)) continue;
                var card = CardRepository.AllCards.GetValueOrDefault(cardId);
                if (card == null || card.Type != CardType.Purple || !IsCardActivated(card, LastDiceResult)) continue;

                switch (cardId)
                {
                    case "stadium":
                        foreach (var p in _players)
                        {
                            if (p.Id == currentPlayer.Id) continue;
                            int take = Math.Min(p.Coins, 2);
                            p.Coins -= take;
                            currentPlayer.Coins += take;
                        }
                        break;

                    case "tv_station":
                        {
                            var targets = _players
                                .Where(p => p.Id != currentPlayer.Id && p.Coins > 0)
                                .ToList();
                            if (targets.Count > 0)
                            {
                                _pendingChoices.Enqueue(new PendingChoice
                                {
                                    Id = Guid.NewGuid().ToString(),
                                    Type = "steal",
                                    CardId = "tv_station",
                                    CardTitle = "Телецентр",
                                    Description = "Выберите игрока, у которого забрать 5 монет:",
                                    Amount = 5,
                                    OwnerPlayerId = currentPlayer.Id,
                                    ValidTargetIds = targets.Select(p => p.Id).ToList()
                                });
                                LastNotification = $"{currentPlayer.Name} активировал Телецентр и выбирает, у кого забрать монеты.";
                            }
                            break;
                        }

                    case "tax":
                        foreach (var p in _players)
                        {
                            if (p.Id == currentPlayer.Id) continue;
                            if (p.Coins >= 10)
                            {
                                int tax = p.Coins / 2;
                                p.Coins -= tax;
                                currentPlayer.Coins += tax;
                            }
                        }
                        break;

                    case "publishing":
                        foreach (var p in _players)
                        {
                            if (p.Id == currentPlayer.Id) continue;
                            int cups = p.OwnedCardIds.Count(id => CardRepository.AllCards[id].IconType == "cup");
                            int take = Math.Min(p.Coins, cups);
                            p.Coins -= take;
                            currentPlayer.Coins += take;
                        }
                        break;

                    case "park":
                        {
                            int total = _players.Sum(p => p.Coins);
                            int baseShare = total / _players.Count;
                            int remainder = total % _players.Count;
                            for (int i = 0; i < _players.Count; i++)
                            {
                                int idx = (CurrentPlayerIndex + i) % _players.Count;
                                _players[idx].Coins = baseShare + (i < remainder ? 1 : 0);
                            }
                            break;
                        }

                    case "business_center":
                        {
                            bool iHaveCard = currentPlayer.OwnedCardIds.Any(id =>
                                CardRepository.AllCards[id].Type != CardType.Purple &&
                                CardRepository.AllCards[id].Type != CardType.Orange);
                            if (!iHaveCard) break;

                            var targets = _players
                                .Where(p => p.Id != currentPlayer.Id &&
                                            p.OwnedCardIds.Any(id =>
                                                CardRepository.AllCards[id].Type != CardType.Purple &&
                                                CardRepository.AllCards[id].Type != CardType.Orange))
                                .ToList();
                            if (targets.Count > 0)
                            {
                                _pendingChoices.Enqueue(new PendingChoice
                                {
                                    Id = Guid.NewGuid().ToString(),
                                    Type = "exchange",
                                    CardId = "business_center",
                                    CardTitle = "Бизнес центр",
                                    Description = "Выберите игрока для обмена предприятием:",
                                    OwnerPlayerId = currentPlayer.Id,
                                    ValidTargetIds = targets.Select(p => p.Id).ToList()
                                });
                                LastNotification = $"{currentPlayer.Name} активировал Бизнес центр и выбирает, с кем обменяться.";
                            }
                            break;
                        }

                    case "repair_company":
                        {
                            var selectableIds = currentPlayer.OwnedCardIds
                                .Where(id => CardRepository.AllCards[id].Type != CardType.Purple &&
                                             CardRepository.AllCards[id].Type != CardType.Orange &&
                                             !currentPlayer.ClosedCards.Contains(id))
                                .Distinct()
                                .ToList();
                            if (selectableIds.Count > 0)
                            {
                                _pendingChoices.Enqueue(new PendingChoice
                                {
                                    Id = Guid.NewGuid().ToString(),
                                    Type = "repair",
                                    CardId = "repair_company",
                                    CardTitle = "Компания по ремонту зданий",
                                    Description = "Выберите предприятие, которое отправится на ремонт:",
                                    OwnerPlayerId = currentPlayer.Id,
                                    SelectableCardIds = selectableIds,
                                    SelectableCardTitles = selectableIds.Select(id => CardRepository.AllCards[id].Title).ToList()
                                });
                                LastNotification = $"{currentPlayer.Name} активировал Компанию по ремонту и выбирает предприятие для ремонта.";
                            }
                            break;
                        }

                    case "conference_center":
                        {
                            var selectableIds = currentPlayer.OwnedCardIds
                                .Where(id => id != cardId
                                          && CardRepository.AllCards[id].Type == CardType.Green
                                          && !currentPlayer.ClosedCards.Contains(id))
                                .Distinct()
                                .ToList();
                            if (selectableIds.Count > 0)
                            {
                                _pendingChoices.Enqueue(new PendingChoice
                                {
                                    Id = Guid.NewGuid().ToString(),
                                    Type = "conference",
                                    CardId = "conference_center",
                                    CardTitle = "Конференц-центр",
                                    Description = "Выберите тип предприятия, которое нужно активировать:",
                                    OwnerPlayerId = currentPlayer.Id,
                                    SelectableCardIds = selectableIds,
                                    SelectableCardTitles = selectableIds.Select(id => CardRepository.AllCards[id].Title).ToList()
                                });
                                LastNotification = $"{currentPlayer.Name} активировал Конференц-центр и выбирает предприятие для активации.";
                            }
                            break;
                        }

                    case "venture_fund":
                        {
                            int amount = currentPlayer.VentureFundCoins;
                            if (amount > 0)
                            {
                                int totalStolen = 0;
                                foreach (var p in _players)
                                {
                                    if (p.Id == currentPlayer.Id) continue;
                                    int take = Math.Min(p.Coins, amount);
                                    p.Coins -= take;
                                    currentPlayer.Coins += take;
                                    totalStolen += take;
                                }
                                currentPlayer.VentureFundCoins = 0;
                                LastNotification = $"{currentPlayer.Name} активировал Венчурный фонд и забрал по {amount} монет у каждого игрока (всего {totalStolen}).";
                            }
                            break;
                        }
                }
            }

            HasRolledThisTurn = true;

            if (hasExtraTurn)
            {
                if (_pendingChoices.Count == 0)
                {
                    HasRolledThisTurn = false;
                    CanReroll = false;
                    HasRerolledThisTurn = false;
                }
                else
                {
                    _pendingExtraTurn = true;
                }
            }
        }

        private void EndTurn()
        {
            HasRolledThisTurn = false;
            HasBoughtThisTurn = false;
            CanReroll = false;
            HasRerolledThisTurn = false;
            HasContributedToVentureFundThisTurn = false;
            LastNotification = null;
            LastDiceResult = 0;
            CurrentPlayerIndex = (CurrentPlayerIndex + 1) % _players.Count;
        }

        public GameMessage GetFullState()
        {
            lock (_lock)
            {
                var state = new GameMessage
                {
                    Type = "GameState",
                    Players = _players.ToList(),
                    CurrentPlayerIndex = CurrentPlayerIndex,
                    DiceResult = LastDiceResult,
                    DiceRoll = LastDiceResult,
                    IsGameOver = IsGameOver,
                    WinnerName = WinnerName,
                    MarketCards = CardRepository.AllCards.Values
                        .Where(c => c.Id != "station" && c.Id != "mall" && c.Id != "amusement" && c.Id != "tower")
                        .ToList(),
                    HasRolledThisTurn = HasRolledThisTurn,
                    HasBoughtThisTurn = HasBoughtThisTurn,
                    CanReroll = CanReroll,
                    PendingChoice = _pendingChoices.Count > 0 ? _pendingChoices.Peek() : null,
                    Notification = LastNotification,
                    HasContributedToVentureFundThisTurn = HasContributedToVentureFundThisTurn
                };

                LastNotification = null;
                return state;
            }
        }

        private void ResetGame()
        {
            CurrentPlayerIndex = 0;
            LastDiceResult = 0;
            IsGameOver = false;
            WinnerName = null;
            HasRolledThisTurn = false;
            HasBoughtThisTurn = false;
            CanReroll = false;
            HasRerolledThisTurn = false;
            HasContributedToVentureFundThisTurn = false;
            LastNotification = null;
            _pendingChoices.Clear();
            _pendingExtraTurn = false;

            foreach (var player in _players)
            {
                player.Coins = 3;
                player.OwnedCardIds.Clear();
                player.OwnedCardIds.Add("wheat");
                player.OwnedCardIds.Add("bakery");
                player.OwnedCardIds.Add("station");
                player.OwnedCardIds.Add("mall");
                player.OwnedCardIds.Add("amusement");
                player.OwnedCardIds.Add("tower");

                player.ClosedCards.Clear();
                player.ClosedCards.Add("station");
                player.ClosedCards.Add("mall");
                player.ClosedCards.Add("amusement");
                player.ClosedCards.Add("tower");

                player.VentureFundCoins = 0;
            }

            foreach (var card in CardRepository.AllCards.Values)
            {
                if (card.Type == CardType.Purple) card.Remaining = 4;
                else if (card.Type != CardType.Orange) card.Remaining = 6;
                else card.Remaining = 4;

                if (card.Id == "wheat" || card.Id == "bakery") card.Remaining -= _players.Count;
            }
        }
    }
}