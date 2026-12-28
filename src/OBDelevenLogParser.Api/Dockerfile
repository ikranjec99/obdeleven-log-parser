# syntax=docker/dockerfile:1

# ---- Build stage ----------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first (cache-friendly: only re-runs when the csproj changes).
# Build context is the repository root (see docker-compose.yml).
COPY Directory.Build.props ./
COPY src/OBDelevenLogParser.Core/OBDelevenLogParser.Core.csproj src/OBDelevenLogParser.Core/
COPY src/OBDelevenLogParser.Api/OBDelevenLogParser.Api.csproj src/OBDelevenLogParser.Api/
RUN dotnet restore src/OBDelevenLogParser.Api/OBDelevenLogParser.Api.csproj

COPY src/ src/
RUN dotnet publish src/OBDelevenLogParser.Api/OBDelevenLogParser.Api.csproj \
    -c Release \
    --no-restore \
    -o /app/publish

# ---- Runtime stage --------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "OBDelevenLogParser.Api.dll"]
