FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Services/BandService/MusicNetworkExplorer.BandService.csproj", "src/Services/BandService/"]
RUN dotnet restore "src/Services/BandService/MusicNetworkExplorer.BandService.csproj"

COPY . .
RUN dotnet publish "src/Services/BandService/MusicNetworkExplorer.BandService.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "MusicNetworkExplorer.BandService.dll"]
