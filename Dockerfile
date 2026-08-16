# ---- Build stage ----
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore first (leverages Docker layer caching).
COPY global.json ./
COPY src/FlowerShop.Web/FlowerShop.Web.csproj src/FlowerShop.Web/
RUN dotnet restore src/FlowerShop.Web/FlowerShop.Web.csproj

# Copy the rest and publish.
COPY . .
RUN dotnet publish src/FlowerShop.Web/FlowerShop.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---- Runtime stage ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Platforms such as Heroku and Azure App Service (containers) inject the port
# via the $PORT environment variable. Bind to it when present, else default.
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Honour Heroku's dynamic $PORT if provided.
ENTRYPOINT ["/bin/sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} dotnet FlowerShop.Web.dll"]
