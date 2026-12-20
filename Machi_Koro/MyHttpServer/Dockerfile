
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["MyHttpServer/MyHttpServer.csproj", "MyHttpServer/"]
COPY ["MiniHttpServer.ORM/MiniHttpServer.ORM.csproj", "MiniHttpServer.ORM/"]
COPY ["MiniTemplatesEngine/MiniTemplatesEngine.csproj", "MiniTemplatesEngine/"]

RUN dotnet restore "MyHttpServer/MyHttpServer.csproj"

COPY . .

WORKDIR "/src/MyHttpServer"
RUN dotnet publish "MyHttpServer.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8888
ENTRYPOINT ["dotnet", "MyHttpServer.dll"]
