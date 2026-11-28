using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using MyHttpServer;
using MyHttpServer.Framework;
using MyHttpServer.Repositories;
using MyHttpServer.Models;

var settingsJson = File.ReadAllText("settings.json");
var settings = JsonSerializer.Deserialize<Settings>(settingsJson);

if (settings != null)
{
    DbContextProvider.Initialize(settings.ConnectionString);
    Console.WriteLine("База данных подключена");

    bool isDocker = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";

    if (isDocker)
    {
        settings.Prefixes = new[] { "http://0.0.0.0:8888/" };
        Console.WriteLine("Режим Docker: слушаем 0.0.0.0:8888");
    }
    else
    {
        settings.Prefixes = new[] { "http://127.0.0.1:8888/" };
        Console.WriteLine("Локальный режим: слушаем 127.0.0.1:8888");
    }
    try
    {
        var userRepo = new UserRepository(DbContextProvider.Db!);
        var admin = await userRepo.GetByUsernameAsync("admin");

        if (admin == null)
        {
            var newAdmin = new User
            {
                username = "admin",
                email = "admin@mail.ru",
                passwordhash = "admin123", 
                role = "Admin"
            };
            await userRepo.AddAsync(newAdmin);
            Console.WriteLine("Пользователь 'admin' создан. (Пароль: admin123)");
        }
        else
        {
            Console.WriteLine("Пользователь 'admin' уже существует.");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Не удалось проверить/создать админа: {ex.Message}. Возможно, таблицы еще не созданы (запустите seed.sql).");
    }
}

HttpServer httpServer = new HttpServer();
httpServer.Start().GetAwaiter().GetResult();