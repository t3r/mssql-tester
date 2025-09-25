# ============================
# 1. Build-Stage
# ============================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

# Projektdateien kopieren und Abhängigkeiten wiederherstellen
COPY *.csproj ./
RUN dotnet restore

# Quellcode kopieren und veröffentlichen
COPY . ./
RUN dotnet publish -c Release -o /app/publish

# ============================
# 2. Runtime-Stage
# ============================
FROM mcr.microsoft.com/dotnet/runtime:8.0 AS runtime

WORKDIR /app

# aus dem Build-Container übernehmen
COPY --from=build /app/publish ./

