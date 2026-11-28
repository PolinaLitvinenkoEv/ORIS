# Этап 1: Сборка
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# 1. Копируем ВСЕ файлы .csproj из зависимых проектов
COPY ["MyHttpServer/MyHttpServer.csproj", "MyHttpServer/"]
COPY ["MiniHttpServer.ORM/MiniHttpServer.ORM.csproj", "MiniHttpServer.ORM/"]
COPY ["MiniTemplatesEngine/MiniTemplatesEngine.csproj", "MiniTemplatesEngine/"]

# 2. Восстанавливаем зависимости
RUN dotnet restore "MyHttpServer/MyHttpServer.csproj"

# 3. Копируем весь остальной код
COPY . .

# 4. Публикуем
WORKDIR "/src/MyHttpServer"
RUN dotnet publish "MyHttpServer.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Этап 2: Запуск
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8888
ENTRYPOINT ["dotnet", "MyHttpServer.dll"]