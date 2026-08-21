FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Gateway/MusicNetworkExplorer.ApiGateway.csproj", "src/Gateway/"]
RUN dotnet restore "src/Gateway/MusicNetworkExplorer.ApiGateway.csproj"

COPY . .
RUN dotnet publish "src/Gateway/MusicNetworkExplorer.ApiGateway.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "MusicNetworkExplorer.ApiGateway.dll"]
