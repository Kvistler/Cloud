FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props SlotBook.slnx ./
COPY src/SlotBook.Shared/SlotBook.Shared.csproj src/SlotBook.Shared/
COPY src/Modules/SlotBook.Identity/SlotBook.Identity.csproj src/Modules/SlotBook.Identity/
COPY src/Modules/SlotBook.Catalog/SlotBook.Catalog.csproj src/Modules/SlotBook.Catalog/
COPY src/Modules/SlotBook.Booking/SlotBook.Booking.csproj src/Modules/SlotBook.Booking/
COPY src/Modules/SlotBook.Notifications/SlotBook.Notifications.csproj src/Modules/SlotBook.Notifications/
COPY src/Hosts/SlotBook.IdentityService/SlotBook.IdentityService.csproj src/Hosts/SlotBook.IdentityService/
COPY src/Hosts/SlotBook.CatalogService/SlotBook.CatalogService.csproj src/Hosts/SlotBook.CatalogService/
COPY src/Hosts/SlotBook.BookingService/SlotBook.BookingService.csproj src/Hosts/SlotBook.BookingService/
COPY src/Hosts/SlotBook.NotificationService/SlotBook.NotificationService.csproj src/Hosts/SlotBook.NotificationService/
COPY src/Hosts/SlotBook.Gateway/SlotBook.Gateway.csproj src/Hosts/SlotBook.Gateway/
COPY src/Hosts/SlotBook.Monolith/SlotBook.Monolith.csproj src/Hosts/SlotBook.Monolith/
RUN dotnet restore SlotBook.slnx

COPY src/ src/

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

FROM build AS publish-identity
RUN dotnet publish src/Hosts/SlotBook.IdentityService/SlotBook.IdentityService.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM runtime AS identity
COPY --from=publish-identity --chown=$APP_UID:$APP_UID /app .
ENTRYPOINT ["dotnet", "SlotBook.IdentityService.dll"]

FROM build AS publish-catalog
RUN dotnet publish src/Hosts/SlotBook.CatalogService/SlotBook.CatalogService.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM runtime AS catalog
COPY --from=publish-catalog --chown=$APP_UID:$APP_UID /app .
ENTRYPOINT ["dotnet", "SlotBook.CatalogService.dll"]

FROM build AS publish-booking
RUN dotnet publish src/Hosts/SlotBook.BookingService/SlotBook.BookingService.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM runtime AS booking
COPY --from=publish-booking --chown=$APP_UID:$APP_UID /app .
ENTRYPOINT ["dotnet", "SlotBook.BookingService.dll"]

FROM build AS publish-notifications
RUN dotnet publish src/Hosts/SlotBook.NotificationService/SlotBook.NotificationService.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM runtime AS notifications
COPY --from=publish-notifications --chown=$APP_UID:$APP_UID /app .
ENTRYPOINT ["dotnet", "SlotBook.NotificationService.dll"]

FROM build AS publish-gateway
RUN dotnet publish src/Hosts/SlotBook.Gateway/SlotBook.Gateway.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM runtime AS gateway
COPY --from=publish-gateway --chown=$APP_UID:$APP_UID /app .
ENTRYPOINT ["dotnet", "SlotBook.Gateway.dll"]

FROM build AS publish-monolith
RUN dotnet publish src/Hosts/SlotBook.Monolith/SlotBook.Monolith.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM runtime AS monolith
COPY --from=publish-monolith --chown=$APP_UID:$APP_UID /app .
ENTRYPOINT ["dotnet", "SlotBook.Monolith.dll"]
