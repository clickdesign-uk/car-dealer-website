# Car Dealer Website - production image
# Build:  docker build -t car-dealer-website .
# Easiest: docker compose up   (see docker-compose.yml)

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/CarDealer.Core/CarDealer.Core.csproj src/CarDealer.Core/
COPY src/CarDealer.Web/CarDealer.Web.csproj src/CarDealer.Web/
RUN dotnet restore src/CarDealer.Web/CarDealer.Web.csproj
COPY src/ src/
RUN dotnet publish src/CarDealer.Web/CarDealer.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# Folders the app writes to: car photos and login encryption keys (mount volumes here).
RUN mkdir -p /app/wwwroot/uploads /home/app/.aspnet/DataProtection-Keys \
    && chown -R "$APP_UID" /app/wwwroot/uploads /home/app/.aspnet
USER $APP_UID

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "CarDealer.Web.dll"]
