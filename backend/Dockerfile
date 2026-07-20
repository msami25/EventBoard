FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY backend/EventBoard.Api.csproj backend/
RUN dotnet restore backend/EventBoard.Api.csproj

COPY backend/ backend/
RUN dotnet publish backend/EventBoard.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .
RUN mkdir -p /app/wwwroot/uploads \
    && chown -R app:app /app

USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

HEALTHCHECK --interval=10s --timeout=5s --start-period=45s --retries=6 \
    CMD curl --fail --silent --show-error http://localhost:8080/api/events > /dev/null || exit 1

ENTRYPOINT ["dotnet", "EventBoard.Api.dll"]
