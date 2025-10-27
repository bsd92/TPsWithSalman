# Étape de build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copier le fichier projet et restaurer les dépendances
COPY *.csproj ./
RUN dotnet restore

# Copier tout le code source et publier l'application
COPY . ./
RUN dotnet publish -c Release -o /app/publish

# Étape runtime
FROM mcr.microsoft.com/dotnet/runtime:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

# Point d'entrée
ENTRYPOINT ["dotnet", "StockNotificationService.dll"]

