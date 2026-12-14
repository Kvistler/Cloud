FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props SlotBook.slnx ./
COPY src/SlotBook.Shared/SlotBook.Shared.csproj src/SlotBook.Shared/
COPY src/Modules/SlotBook.Identity/SlotBook.Identity.csproj src/Modules/SlotBook.Identity/
COPY src/Modules/SlotBook.Catalog/SlotBook.Catalog.csproj src/Modules/SlotBook.Catalog/
COPY src/Modules/SlotBook.Booking/SlotBook.Booking.csproj src/Modules/SlotBook.Booking/
COPY src/Hosts/SlotBook.Monolith/SlotBook.Monolith.csproj src/Hosts/SlotBook.Monolith/
RUN dotnet restore src/Hosts/SlotBook.Monolith/SlotBook.Monolith.csproj

COPY src/ src/
RUN dotnet publish src/Hosts/SlotBook.Monolith/SlotBook.Monolith.csproj \
    -c Release -o /app --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS runtime
WORKDIR /app
COPY --from=build --chown=$APP_UID:$APP_UID /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "SlotBook.Monolith.dll"]
