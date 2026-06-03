FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore PuntoVenta.Api/PuntoVenta.Api.csproj
RUN dotnet publish PuntoVenta.Api/PuntoVenta.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y libfontconfig1 && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
CMD ["sh", "-c", "export ASPNETCORE_URLS=http://+:${PORT:-8080} && exec dotnet PuntoVenta.Api.dll"]
