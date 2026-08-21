FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Services/ImageService/MusicNetworkExplorer.ImageService.csproj", "src/Services/ImageService/"]
RUN dotnet restore "src/Services/ImageService/MusicNetworkExplorer.ImageService.csproj"

COPY . .
RUN dotnet publish "src/Services/ImageService/MusicNetworkExplorer.ImageService.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "MusicNetworkExplorer.ImageService.dll"]
