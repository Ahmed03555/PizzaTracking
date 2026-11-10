# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project files first → "dotnet restore" layer is cached until a csproj changes.
COPY PizzaTracking.Domain/PizzaTracking.Domain.csproj PizzaTracking.Domain/
COPY PizzaTracking.Application/PizzaTracking.Application.csproj PizzaTracking.Application/
COPY PizzaTracking.Infrastructure/PizzaTracking.Infrastructure.csproj PizzaTracking.Infrastructure/
COPY PizzaTracking.WebAPI/PizzaTracking.WebAPI.csproj PizzaTracking.WebAPI/
RUN dotnet restore PizzaTracking.WebAPI/PizzaTracking.WebAPI.csproj

COPY PizzaTracking.Domain/ PizzaTracking.Domain/
COPY PizzaTracking.Application/ PizzaTracking.Application/
COPY PizzaTracking.Infrastructure/ PizzaTracking.Infrastructure/
COPY PizzaTracking.WebAPI/ PizzaTracking.WebAPI/
RUN dotnet publish PizzaTracking.WebAPI/PizzaTracking.WebAPI.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# ---------- runtime (small image, non-root) ----------
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# curl is only used by the container HEALTHCHECK.
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

COPY --from=build /app .
RUN mkdir -p /app/wwwroot/images/pizzas && chown -R app:app /app/wwwroot

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_gcServer=1 \
    DOTNET_TieredPGO=1
EXPOSE 8080
USER app

HEALTHCHECK --interval=15s --timeout=3s --start-period=30s --retries=3 \
  CMD curl -fs http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "PizzaTracking.WebAPI.dll"]
