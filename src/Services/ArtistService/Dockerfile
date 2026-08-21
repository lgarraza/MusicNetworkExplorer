FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Services/ArtistService/MusicNetworkExplorer.ArtistService.csproj", "src/Services/ArtistService/"]
RUN dotnet restore "src/Services/ArtistService/MusicNetworkExplorer.ArtistService.csproj"

COPY . .
RUN dotnet publish "src/Services/ArtistService/MusicNetworkExplorer.ArtistService.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "MusicNetworkExplorer.ArtistService.dll"]
