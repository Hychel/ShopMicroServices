# =====================================================================
# Notifications.Service (споживач order.completed / order.cancelled)
# Багатоступенева (multi-stage) збірка. Контекст збірки = корінь рішення,
# тому що сервіс залежить від спільних проєктів Shop.Contracts та Shop.Common.
# =====================================================================

# ---------- Стадія 1: збірка (великий образ з .NET SDK) ----------
# Беремо офіційний образ з SDK: у ньому є компілятор і dotnet restore/publish.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
# Робоча директорія всередині образу; усі наступні команди виконуються в ній.
WORKDIR /src

# Спочатку копіюємо ЛИШЕ .csproj-файли: шар із restore кешується Docker-ом
# і не перебудовується, поки не змінилися залежності (швидші повторні збірки).
COPY Shop.Contracts/Shop.Contracts.csproj Shop.Contracts/
COPY Shop.Common/Shop.Common.csproj Shop.Common/
COPY Shop.Consumer.Notifications/Shop.Consumer.Notifications.csproj Shop.Consumer.Notifications/
# Завантажуємо NuGet-пакети (RabbitMQ.Client, OpenTelemetry тощо).
RUN dotnet restore Shop.Consumer.Notifications/Shop.Consumer.Notifications.csproj

# Тепер копіюємо вихідний код (проєкти, від яких залежить сервіс).
COPY Shop.Contracts/ Shop.Contracts/
COPY Shop.Common/ Shop.Common/
COPY Shop.Consumer.Notifications/ Shop.Consumer.Notifications/
# Публікуємо Release-збірку у /app/publish. --no-restore — пакети вже завантажені;
# UseAppHost=false — не генеруємо зайвий нативний запускач.
RUN dotnet publish Shop.Consumer.Notifications/Shop.Consumer.Notifications.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Стадія 2: фінальний образ (малий образ лише з ASP.NET Runtime) ----------
# SDK, вихідний код і проміжні файли у фінальний образ не потрапляють.
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
# Kestrel слухає порт 8080 на всіх інтерфейсах контейнера.
ENV ASPNETCORE_URLS=http://+:8080
# Документуємо порт (публікується через docker-compose).
EXPOSE 8080
# Копіюємо з першої стадії тільки готовий результат публікації.
COPY --from=build /app/publish .
# Команда запуску контейнера.
ENTRYPOINT ["dotnet", "Shop.Consumer.Notifications.dll"]
