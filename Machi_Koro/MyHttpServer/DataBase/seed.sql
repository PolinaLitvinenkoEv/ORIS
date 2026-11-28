
DROP TABLE IF EXISTS feedbacks CASCADE;
DROP TABLE IF EXISTS questions CASCADE;
DROP TABLE IF EXISTS coins CASCADE;
DROP TABLE IF EXISTS cards CASCADE;
DROP TABLE IF EXISTS users CASCADE;


CREATE TABLE users (
    id SERIAL PRIMARY KEY,
    username VARCHAR(100) NOT NULL,
    passwordhash VARCHAR(255) NOT NULL,
    email VARCHAR(255) NOT NULL,
    role VARCHAR(50) DEFAULT 'User',
    reset_token VARCHAR(255)
);

CREATE TABLE cards (
    id SERIAL PRIMARY KEY,
    title VARCHAR(255) NOT NULL,
    type VARCHAR(50) NOT NULL,
    typename VARCHAR(50) NOT NULL,
    imagepath VARCHAR(255) NOT NULL,
    backimage VARCHAR(255) NOT NULL,
    cost INT NOT NULL,
    effect TEXT NOT NULL
);

CREATE TABLE coins (
    id SERIAL PRIMARY KEY,
    value INT NOT NULL,
    title VARCHAR(100) NOT NULL,
    frontimage VARCHAR(255) NOT NULL,
    backimage VARCHAR(255) NOT NULL
);

CREATE TABLE feedbacks (
    id SERIAL PRIMARY KEY,
    username VARCHAR(100) NOT NULL,
    email VARCHAR(100) NOT NULL,
    subject VARCHAR(255) NOT NULL,
    message TEXT NOT NULL,
    createdat TIMESTAMP NOT NULL
);

CREATE TABLE questions (
    id SERIAL PRIMARY KEY,
    username VARCHAR(100) NOT NULL,
    email VARCHAR(100) NOT NULL,
    message TEXT NOT NULL,
    answer TEXT,
    createdat TIMESTAMP NOT NULL
);

INSERT INTO cards (title, type, typename, imagepath, backimage, cost, effect) VALUES
('Пшеничное поле', 'blue', 'Синяя', 'Images/cards/field.png', 'Images/cards/field_return.png', 1, 'Доход из банка в ход любого игрока. Бросай кубик. Если выпадет 1 — получаешь 1 монету.'),
('Ферма', 'blue', 'Синяя', 'Images/cards/farm.png', 'Images/cards/farm_return.png', 1, 'Доход из банка в ход любого игрока. Бросай кубик. Если выпадет 2 — получаешь 1 монету.'),
('Кукурузное поле', 'blue', 'Синяя', 'Images/cards/corn_field.png', 'Images/cards/corn_field_return.png', 2, 'Если у вас построено не более 1 достопримечательности: доход из банка в ход любого игрока. Бросай кубик. Если выпадет 3 или 4 — получаешь 1 монету.'),
('Цветник', 'blue', 'Синяя', 'Images/cards/bloom.png', 'Images/cards/bloom_return.png', 2, 'Доход из банка в ход любого игрока. Бросай кубик. Если выпадет 4 — получаешь 1 монету.'),
('Виноградник', 'blue', 'Синяя', 'Images/cards/vineyard.png', 'Images/cards/vineyard_return.png', 3, 'Доход из банка в ход любого игрока. Бросай кубик. Если выпадет 7 — получаешь 3 монеты.'),
('Заповедник', 'blue', 'Синяя', 'Images/cards/reserve.png', 'Images/cards/reserve_return.png', 3, 'Доход из банка в ход любого игрока. Бросай кубик. Если выпадет 5 — получаешь 1 монету.'),
('Рудник', 'blue', 'Синяя', 'Images/cards/mine.png', 'Images/cards/mine_return.png', 6, 'Доход из банка в ход любого игрока. Бросай кубик. Если выпадет 9 — получаешь 5 монет.'),
('Рыбацкий баркас', 'blue', 'Синяя', 'Images/cards/fishing_boat.png', 'Images/cards/fishing_boat_return.png', 2, 'Если у вас есть ПОРТ: доход из банка в ход любого игрока. Бросай кубик. Если выпадет 8 — получаешь 3 монеты.'),
('Траулер', 'blue', 'Синяя', 'Images/cards/trawler.png', 'Images/cards/trawler_return.png', 5, 'Если у вас есть ПОРТ: доход из банка в ход любого игрока. Активный игрок бросает 2 кубика. Если выпадет 12, 13 или 14 — получаешь монеты.'),
('Яблоневый сад', 'blue', 'Синяя', 'Images/cards/apple_garden.png', 'Images/cards/apple_garden_return.png', 3, 'Доход из банка в ход любого игрока. Бросай кубик. Если выпадет 10 — получаешь 3 монеты.'),
('Пекарня', 'green', 'Зелёная', 'Images/cards/bakery.png', 'Images/cards/bakery_return.png', 1, 'Доход из банка в свой ход. Бросай кубик. Если выпадет 2 или 3 — получаешь 1 монету.'),
('Универмаг', 'green', 'Зелёная', 'Images/cards/department_store.png', 'Images/cards/department_store_return.png', 2, 'Если у вас построено не более 1 достопримечательности: доход из банка в свой ход. Бросай кубик. Если выпадет 2 — получаешь 2 монеты.'),
('Супермаркет', 'green', 'Зелёная', 'Images/cards/super_market.png', 'Images/cards/super_market_return.png', 2, 'Доход из банка в свой ход. Бросай кубик. Если выпадет 4 — получаешь 3 монеты.'),
('Компания по сносу зданий', 'green', 'Зелёная', 'Images/cards/demolition_company.png', 'Images/cards/demolition_company_return.png', 2, 'Доход из банка в свой ход. Вы должны перевернуть 1 карту вашей достопримечательности лицом вниз, затем получаете 8 монет.'),
('Кредитное бюро', 'green', 'Зелёная', 'Images/cards/credit_bureau.png', 'Images/cards/credit_bureau_return.png', 0, 'Построив это предприятие, получаете 5 монет. Плата банку в свой ход: если выпадет 5 или 6 — отдаете 2 монеты.'),
('Цветочный магазин', 'green', 'Зелёная', 'Images/cards/flower_shop.png', 'Images/cards/flower_shop_return.png', 1, 'Доход из банка в свой ход. За каждый ваш Цветник получаете 1 монету.'),
('Сыроварня', 'green', 'Зелёная', 'Images/cards/cheese_factory.png', 'Images/cards/cheese_factory_return.png', 5, 'Доход из банка в свой ход. За каждую вашу Коровью ферму получаете 3 монеты.'),
('Мебельная фабрика', 'green', 'Зелёная', 'Images/cards/furniture_factory.png', 'Images/cards/furniture_factory_return.png', 3, 'Доход из банка в свой ход. За каждый ваш Лес получаете 3 монеты.'),
('Винный завод', 'green', 'Зелёная', 'Images/cards/winery.png', 'Images/cards/winery_return.png', 3, 'Доход из банка в свой ход. За каждый ваш Виноградник получаете 6 монет. Затем закройте завод на ремонт (переверните карту).'),
('Фабрика напитков', 'green', 'Зелёная', 'Images/cards/beverage_factory.png', 'Images/cards/beverage_factory_return.png', 5, 'Доход из банка в свой ход. За каждое ваше предприятие (с иконкой чашки) получаете 1 монету.'),
('Овощной рынок', 'green', 'Зелёная', 'Images/cards/vegetable_market.png', 'Images/cards/vegetable_market_return.png', 2, 'Доход из банка в свой ход. За каждое ваше предприятие (с иконкой пшеницы) получаете 2 монеты.'),
('Продуктовый склад', 'green', 'Зелёная', 'Images/cards/grocery_warehouse.png', 'Images/cards/grocery_warehouse_return.png', 2, 'Доход из банка в свой ход. За каждое ваше предприятие (с иконкой животноводства) получаете 2 монеты.'),
('Транспортная компания', 'green', 'Зелёная', 'Images/cards/transport_company.png', 'Images/cards/transport_company_return.png', 2, 'Доход из банка в свой ход. 1 свое не-фиолетовое предприятие отдайте другому игроку, затем получаете 4 монеты.'),
('Кафе', 'red', 'Красная', 'Images/cards/cafe.png', 'Images/cards/cafe_return.png', 2, 'Доход из средств активного игрока. Бросай кубик. Если выпадет 3 — забираешь 1 монету у бросившего.'),
('Ресторан', 'red', 'Красная', 'Images/cards/restaurant.png', 'Images/cards/restaurant_return.png', 3, 'Если у вас есть 2 и более достопримечательности: доход из средств активного игрока. Бросай кубик. Если выпадет 9 или 10 — забираешь 2 монеты у бросившего.'),
('Пиццерия', 'red', 'Красная', 'Images/cards/pizzeria.png', 'Images/cards/pizzeria_return.png', 1, 'Доход из средств активного игрока. Бросай кубик. Если выпадет 7 — забираешь 1 монету у бросившего.'),
('Бургерная', 'red', 'Красная', 'Images/cards/burger.png', 'Images/cards/burger_return.png', 1, 'Доход из средств активного игрока. Бросай кубик. Если выпадет 8 — забираешь 1 монету у бросившего.'),
('Закусочная', 'red', 'Красная', 'Images/cards/snack_bar.png', 'Images/cards/snack_bar_return.png', 3, 'Доход из средств активного игрока. Бросай кубик. Если выпадет 9 или 10 — забираешь 2 монеты у бросившего.'),
('Суши-бар', 'red', 'Красная', 'Images/cards/sushi_bar.png', 'Images/cards/sushi_bar_return.png', 4, 'Если у вас есть ПОРТ: доход из средств активного игрока. Бросай кубик. Если выпадет 1 — забираешь 3 монеты у бросившего.'),
('Элитный бар', 'red', 'Красная', 'Images/cards/elite_bar.png', 'Images/cards/elite_bar_return.png', 4, 'Если у вас 3 и более достопримечательности: доход из средств активного игрока. Бросай кубик. Если выпадет 12, 13 или 14 — забираешь ВСЕ монеты у бросившего.'),
('Стадион', 'purple', 'Фиолетовая', 'Images/cards/stadium.png', 'Images/cards/stadium_return.png', 6, 'Доход с других игроков в свой ход. Бросай кубик. Если выпадет 6 — возьмите у каждого игрока по 2 монеты.'),
('Телецентр', 'purple', 'Фиолетовая', 'Images/cards/television_center.png', 'Images/cards/television_center_return.png', 7, 'Доход с других игроков в свой ход. Бросай кубик. Если выпадет 6 — возьмите у одного игрока 5 монет.'),
('Бизнес центр', 'purple', 'Фиолетовая', 'Images/cards/business_center.png', 'Images/cards/business_center_return.png', 8, 'Доход с других игроков в свой ход. Бросай кубик. Если выпадет 6 — можете обменяться одним не-фиолетовым предприятием с другим игроком.'),
('Издательство', 'purple', 'Фиолетовая', 'Images/cards/publishing_house.png', 'Images/cards/publishing_house_return.png', 5, 'Доход с других игроков в свой ход. Бросай кубик. Если выпадет 7 — все игроки отдают вам за каждое свое предприятие (кафе/магазин) 1 монету.'),
('Компания по ремонту зданий', 'purple', 'Фиолетовая', 'Images/cards/company_repair_buildings.png', 'Images/cards/company_repair_buildings_return.png', 4, 'Доход с других игроков в свой ход. Бросай кубик. Если выпадет 8 — выберите 1 не-фиолетовое предприятие. Все его версии закрываются на ремонт, за каждое из них получаете 1 монету.'),
('Налоговая', 'purple', 'Фиолетовая', 'Images/cards/tax.png', 'Images/cards/tax_return.png', 4, 'Доход с других игроков в свой ход. Бросай кубик. Если выпадет 8 или 9 — все игроки, имеющие 10 и более монет, отдают вам половину своих денег (округление в меньшую сторону).'),
('Венчурный фонд', 'purple', 'Фиолетовая', 'Images/cards/venture_fund.png', 'Images/cards/venture_fund_return.png', 1, 'Доход с других игроков в свой ход. В конце каждого своего хода можете положить 1 свою монету на эту карту. Забрать у каждого игрока: сколько монет на карте.'),
('Конференц-центр', 'purple', 'Фиолетовая', 'Images/cards/conference_center.png', 'Images/cards/conference_center_return.png', 7, 'Активация в свой ход. Бросай кубик. Если выпадет 10 — выберите 1 не-фиолетовое предприятие. Все ваши предприятия этого вида можно активировать, затем вернуть карту центра на рынок.'),
('Парк', 'purple', 'Фиолетовая', 'Images/cards/park.png', 'Images/cards/park_return.png', 3, 'Доход с других игроков в свой ход. Бросай кубик. Если выпадет 11, 12 или 13 — соберите монеты со всех игроков и раздайте поровну, недостающие монеты возьмите из банка.'),
('Ратуша', 'orange', 'Оранжевая', 'Images/cards/town_hall.png', 'Images/cards/town_hall_return.png', 0, 'Доход из банка в свой ход. Если у вас нет монет перед строительством — получаете 1 монету.'),
('Порт', 'orange', 'Оранжевая', 'Images/cards/port.png', 'Images/cards/port_return.png', 2, 'Активация в свой ход. Если результат броска кубика 10 и более, можно добавить 2 к результату броска.'),
('Банк', 'orange', 'Оранжевая', 'Images/cards/bank.png', 'Images/cards/bank_return.png', 3, 'Доход из банка в свой ход. Если в результате броска кубик падает на ребро (выпал дубль) — получаете 3 монеты.'),
('Вокзал', 'orange', 'Оранжевая', 'Images/cards/station.png', 'Images/cards/station_return.png', 4, 'Активация в свой ход. Можно бросать 2 кубика вместо 1.'),
('Торговый центр', 'orange', 'Оранжевая', 'Images/cards/center.png', 'Images/cards/center_return.png', 10, 'Активация в ход любого игрока. Каждое ваше предприятие (с иконками чашки и магазина) приносит на 1 монету больше.'),
('Телебашня', 'orange', 'Оранжевая', 'Images/cards/tower.png', 'Images/cards/tower_return.png', 16, 'Активация в свой ход. Если на кубиках выпал дубль, сделайте еще 1 ход.'),
('Парк развлечений', 'orange', 'Оранжевая', 'Images/cards/entertainment_park.png', 'Images/cards/entertainment_park_return.png', 22, 'Активация в свой ход. Можете 1 раз перебросить свои кубики.'),
('Аквапарк', 'orange', 'Оранжевая', 'Images/cards/aquapark.png', 'Images/cards/aquapark_return.png', 22, 'Активация в свой ход. Можете бросить 3 кубика, а затем выбрать и оставить только два из них.'),
('Аэропорт', 'orange', 'Оранжевая', 'Images/cards/airport.png', 'Images/cards/airport_return.png', 30, 'Доход из банка в свой ход. Если в этом ходу пропустить фазу строительства, получаете 10 монет.');

INSERT INTO coins (value, title, frontimage, backimage) VALUES
(1, '1 монета', 'Images/extras/coin_1.png', 'Images/extras/coin_1_back.png'),
(5, '5 монет', 'Images/extras/coin_5.png', 'Images/extras/coin_5_back.png'),
(10, '10 монет', 'Images/extras/coin_10.png', 'Images/extras/coin_10_back.png'),
(20, '20 монет', 'Images/extras/coin_20.png', 'Images/extras/coin_20_back.png');