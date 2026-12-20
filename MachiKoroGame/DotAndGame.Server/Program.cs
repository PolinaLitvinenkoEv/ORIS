using System.Net;
using System.Net.Sockets;
using DotAndGame.Server;
using DotAndGame.Shared;

var server = new TcpListener(IPAddress.Any, 8888);
var gameState = new GameState();
var clients = new List<ClientHandler>();

void Broadcast(string senderId, GameMessage message)
{
    lock (clients)
    {
        foreach (var client in clients.ToList())
        {
            if (client.Id != senderId) client.SendMessage(message);
        }
    }
}

Console.WriteLine("Сервер MACHI KORO запущен");
Console.WriteLine("Ожидание 4 игроков...");
server.Start();

while (true)
{
    var tcpClient = await server.AcceptTcpClientAsync();

    void OnDisconnected(ClientHandler h)
    {
        lock (clients)
        {
            clients.Remove(h);
            Console.WriteLine($"[ОТКЛЮЧЕНИЕ] Клиент отключен. Всего подключено: {clients.Count}/4");
        }
    }

    var handler = new ClientHandler(tcpClient, gameState, Broadcast, OnDisconnected);

    lock (clients)
    {
        clients.Add(handler);
        Console.WriteLine($"[ПОДКЛЮЧЕНИЕ] Новый клиент. Всего подключено: {clients.Count}/4");
    }

    _ = handler.HandleAsync();
}