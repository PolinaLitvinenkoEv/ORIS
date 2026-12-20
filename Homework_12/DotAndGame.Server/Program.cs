using System.Net;
using System.Net.Sockets;
using DotAndGame.Server;
using DotAndGame.Shared;
using System.Text.Json;

var server = new TcpListener(IPAddress.Any, 8888);
var gameState = new GameState();
var clients = new List<ClientHandler>();
void Broadcast(string senderId, GameMessage message)
{
    string json = JsonSerializer.Serialize(message);
    foreach (var client in clients)
    {
        if (client.Id != senderId)
        {
            client.SendMessage(json);
        }
    }
}

Console.WriteLine("Сервер запущен. Ожидание подключений...");
server.Start();

while (true)
{
    var tcpClient = await server.AcceptTcpClientAsync();
    var handler = new ClientHandler(tcpClient, gameState, Broadcast);
    clients.Add(handler);
    _ = handler.HandleAsync();
}