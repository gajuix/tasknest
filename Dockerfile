# ── Stage 1: Build ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Proje dosyalarını kopyala, restore için katman önbelleği oluştur
COPY src/TaskNest.Core/TaskNest.Core.csproj             src/TaskNest.Core/
COPY src/TaskNest.Application/TaskNest.Application.csproj src/TaskNest.Application/
COPY src/TaskNest.Infrastructure/TaskNest.Infrastructure.csproj src/TaskNest.Infrastructure/
COPY src/TaskNest.Api/TaskNest.Api.csproj               src/TaskNest.Api/

RUN dotnet restore src/TaskNest.Api/TaskNest.Api.csproj

# Tüm kaynak kodunu kopyala ve yayımla
COPY . .
RUN dotnet publish src/TaskNest.Api/TaskNest.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# ── Stage 2: Runtime ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Non-root kullanıcıya geç (güvenlik)
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser

COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "TaskNest.Api.dll"]
