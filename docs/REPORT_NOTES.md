# Чернетка матеріалів для звітів (лаби 3 та 4)

## Лаба 3

### 1. Сервіси, межі та способи комунікації

| Сервіс | Відповідальність (з лаби 1) | Власні дані | Синхронно (REST) | Асинхронно (RabbitMQ) |
|---|---|---|---|---|
| Order | OrderManagementComponent | Event Store замовлень | викликає Catalog, Inventory, Payment (класичний варіант) | публікує `order.*`; слухає `payment.*`, `stock.rejected` |
| Catalog | CatalogComponent | товари | `GET /api/catalog/products` | — |
| Inventory | InventoryComponent | залишки | `POST /api/inventory/reserve` | слухає `order.placed`; публікує `stock.*` |
| Payment | PaymentComponent | журнал оплат | `POST /api/payments/charge` | слухає `stock.reserved`; публікує `payment.*` |
| Projection | (Query side CQRS) | Read Model | `GET /api/readmodel/orders` | слухає `order.#` |
| Notifications | NotificationService | журнал листів | `GET /api/notifications` | слухає `order.completed`, `order.cancelled` |
| Gateway | рівень API | — | маршрутизація (YARP) | — |

Застосовані підходи: класичні мікросервіси (REST), event-driven з хореографією (без центрального
оркестратора), API Gateway, CQRS + Event Sourcing (з лаби 2), Database-per-Service (кожен сервіс має власне сховище).

### 2. Класичний vs event-driven (бізнес-функція «оформлення замовлення»)

| Критерій | Класичний (REST) | Event-driven (хореографія) |
|---|---|---|
| Затримка відповіді клієнту | сума викликів: ≈ 100 мс (склад) + 200 мс (оплата) + мережа/серіалізація | мілісекунди: лише публікація `order.placed` |
| Час до фінального статусу | та сама відповідь | ≈ та сама сума + затримки брокера, але клієнт не чекає |
| Складність розробки | нижча: лінійний код, один стек виклику | вища: кілька споживачів, події, компенсації |
| Зв'язність | висока (Order знає адреси Inventory/Payment) | низька (Order знає лише обмінник і події) |
| Відновлення після збою | при падінні Payment замовлення одразу скасовується (потрібен retry/Circuit Breaker) | повідомлення чекає в черзі; після старту Payment процес завершується сам |
| Узгодженість | майже синхронна | eventual consistency |
| Відстеження | одна лінійна траса | траса через брокер; потрібна передача `traceparent` |

> Затримки в таблиці — розрахункові (в сервісах є `Thread.Sleep` 100/200 мс для імітації роботи).
> У звіт вставте власні значення з UI (`elapsedMs`) та з Jaeger.

### 3. Обмін повідомленнями — брокер з лаби 2
Обмінник `shop.events` (topic). Черги: `orders.projection` (`order.#`), `orders.notifications`
(`order.completed`, `order.cancelled`), `inventory.orders` (`order.placed`), `payments.orders` (`stock.reserved`),
`orders.saga` (`payment.processed`, `payment.failed`, `stock.rejected`).

### 4. Моніторинг і трасування
OpenTelemetry підключено у `Shop.Common/ShopTelemetry.cs` (ASP.NET Core + HttpClient + власні span-и).
Контекст трасування через RabbitMQ передається заголовком `traceparent` (див. `EventPublisher` / `EventConsumerService`).
Експорт — OTLP/gRPC у Jaeger (`OTEL_EXPORTER_OTLP_ENDPOINT=http://jaeger:4317`).

### 5. UI
`Shop.Gateway/wwwroot/index.html` — запуск обох сценаріїв, перегляд Read Model, залишків і сповіщень.

## Лаба 4

### Dockerfile (кожен сервіс має однакову структуру; коментарі — у самих файлах)

| Рядок | Роль |
|---|---|
| `FROM …/dotnet/sdk:8.0 AS build` | образ зі SDK для збірки; `AS build` — ім'я стадії |
| `WORKDIR /src` | робоча директорія |
| `COPY *.csproj` + `RUN dotnet restore` | відновлення пакетів окремим шаром → кешування залежностей |
| `COPY` вихідного коду | додаємо код після restore, щоб зміни коду не скидали кеш пакетів |
| `RUN dotnet publish -c Release -o /app/publish` | збірка релізу |
| `FROM …/dotnet/aspnet:8.0 AS final` | другий, легкий образ лише з runtime |
| `ENV ASPNETCORE_URLS=http://+:8080` + `EXPOSE 8080` | порт, який слухає Kestrel |
| `COPY --from=build /app/publish .` | переносимо тільки результат збірки |
| `ENTRYPOINT ["dotnet","X.dll"]` | команда запуску контейнера |

### docker-compose.yml

| Елемент | Роль |
|---|---|
| `rabbitmq` (`rabbitmq:4-management`) + `healthcheck` | брокер із веб-консоллю; інші сервіси чекають `service_healthy` |
| `jaeger` | колектор і UI трасувань, порт 16686, OTLP 4317 всередині мережі |
| `build.context: .` + `dockerfile` | контекст — корінь рішення, бо сервіси залежать від спільних проєктів |
| `environment` (`RabbitMQ__Host=rabbitmq`) | адреса брокера = ім'я сервісу (спільна мережа compose) |
| `Services__*` | адреси сусідніх сервісів для REST-викликів |
| `depends_on` | порядок запуску |
| `ports` | `5000` UI/API, `5080` Swagger Order, `5672/15672` RabbitMQ, `16686` Jaeger |

### Оптимізація (завдання 5)
Single-stage (`docker/Dockerfile.single-stage`) залишає в образі SDK, вихідний код і проміжні файли;
multi-stage переносить у фінальний образ лише `/app/publish` на базі `aspnet`. Виміряйте
`bash scripts/compare-sizes.sh` і занесіть значення до таблиці «до / після».

### Зміни відносно лаби 2, потрібні для Docker
* Споживачі більше не чекають на `Console.ReadLine()` (у контейнері без TTY він повертається одразу, і процес завершується) —
  тепер це `BackgroundService` усередині веб-хоста.
* Додано повторні спроби підключення до RabbitMQ (брокер стартує повільніше за сервіси).
* Адреса брокера — зі змінної середовища `RabbitMQ__Host`.
