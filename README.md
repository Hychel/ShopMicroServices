# Інтернет-магазин: мікросервіси + RabbitMQ + OpenTelemetry/Jaeger + Docker

Один проєкт, який закриває **лабораторну №3** (мікросервісна архітектура, класичний vs event-driven,
трасування, UI) та **лабораторну №4** (Docker-образи, docker-compose, RabbitMQ, multi-stage).
Побудований поверх вашої лаби 2 (`shop.events`, агрегат замовлення, Projection, Notifications).

## Архітектура

```
 Браузер ──► Gateway (YARP) :5000 ──┬─► Order.Service     (Shop.Producer.API)  ── REST ─► Catalog / Inventory / Payment
   (UI)                             ├─► Catalog.Service
                                    ├─► Inventory.Service ─┐
                                    ├─► Payment.Service   ─┼── RabbitMQ (topic exchange "shop.events")
                                    ├─► Projection.Service ┤        order.* · stock.* · payment.*
                                    └─► Notifications     ─┘
 Усі сервіси ── OpenTelemetry (OTLP) ──► Jaeger :16686
```

| Сервіс | Проєкт | Що робить |
|---|---|---|
| Gateway + UI | `Shop.Gateway` | єдина точка входу (YARP), віддає сторінку UI |
| Order | `Shop.Producer.API` | Command side лаби 2 + два варіанти оформлення замовлення |
| Catalog | `Shop.Catalog.Service` | товари (REST) |
| Inventory | `Shop.Inventory.Service` | склад: REST + споживач `order.placed` |
| Payment | `Shop.Payment.Service` | оплата: REST + споживач `stock.reserved`, імітація збою |
| Projection | `Shop.Consumer.Projection` | Query side: Read Model (`order.#`) |
| Notifications | `Shop.Consumer.Notifications` | лише `order.completed`, `order.cancelled` |
| Спільне | `Shop.Contracts`, `Shop.Common` | події/DTO; RabbitMQ-обгортки, OpenTelemetry |

**Два варіанти однієї функції «оформити замовлення»**

* **Класичний** (`POST /api/orders/checkout-classic`): Order синхронно викликає Catalog → Inventory → Payment по REST.
* **Event-driven, хореографія** (`POST /api/orders/checkout`): Order публікує `order.placed` і одразу відповідає;
  далі `order.placed → stock.reserved → payment.processed → order.paid/shipped/completed → notification`.
  При відмові — `stock.rejected` / `payment.failed` → `order.cancelled` (компенсація).

## Запуск покроково

Потрібен лише Docker (з `docker compose`). .NET SDK на машині **не потрібен** — усе збирається в контейнерах.

### Варіант A. GitHub Codespaces (якщо Docker не ставиться на ноутбук)

1. Розпакуйте цей ZIP на своєму ноутбуці.
2. На github.com створіть **новий приватний репозиторій** (New repository).
3. У ньому натисніть **Add file → Upload files** і перетягніть **вміст** розпакованої папки
   (теку `Shop.Gateway`, файл `docker-compose.yml` тощо мають лежати в корені репозиторію). **Commit changes**.
4. Кнопка **Code → Codespaces → Create codespace on main**. Через хвилину відкриється VS Code у браузері.
5. У вікні **Terminal** виконайте (крок «Команди» нижче).
6. Внизу відкрийте вкладку **PORTS**: порти `5000` (UI), `5080` (Swagger), `15672` (RabbitMQ), `16686` (Jaeger)
   відкриваються кліком по іконці глобуса.

### Варіант B. Docker Desktop / Linux

Відкрийте термінал у папці, де лежить `docker-compose.yml`.

### Команди

```bash
# 1. Зібрати образи та запустити весь стек (перший раз 3–6 хв: завантаження образів і NuGet)
docker compose up --build -d

# 2. Стан контейнерів — це скріншот для лаби 4 (завдання 3)
docker ps

# 3. Логи (скріншот «логи успішної взаємодії»)
docker compose logs -f --tail=30 order inventory payment projection notifications
#   вихід із логів: Ctrl+C
```

Очікуваний `docker ps`: 9 контейнерів — `shop-gateway`, `shop-order`, `shop-catalog`, `shop-inventory`,
`shop-payment`, `shop-projection`, `shop-notifications`, `shop-rabbitmq` (healthy), `shop-jaeger`.

| Що | Адреса |
|---|---|
| **UI магазину** | http://localhost:5000 |
| Swagger Order.Service | http://localhost:5080/swagger |
| RabbitMQ (guest / guest) | http://localhost:15672 |
| **Jaeger** | http://localhost:16686 |

### Демонстрація викладачу (порядок показу)

1. `docker ps` — усе запущено.
2. Відкрити UI (`:5000`). Оформити замовлення **класичним** способом (iPhone × 1) → статус `Completed`,
   відповідь показує `elapsedMs`.
3. Оформити **event-driven** → відповідь приходить миттєво зі статусом `Placed`, за 1–2 с у таблиці
   (Read Model) стає `Completed`, з'являється сповіщення.
4. У **Jaeger**: Service = `shop-gateway` → Find Traces. Показати:
   * трасу класичного оформлення (ланцюг `gateway → order → catalog/inventory/payment`);
   * трасу event-driven (спани `publish …` / `process …` через RabbitMQ в одній трасі).
5. **Сценарій з помилкою**: увімкнути «Імітувати збій оплати» і запустити обидва варіанти →
   замовлення `Cancelled`, у Jaeger червоні спани (`payment.charge`, HTTP 503).
6. **Реальний збій сервісу**:
   ```bash
   docker compose stop payment
   ```
   * Класичний варіант → одразу `Cancelled` (сервіс недоступний), у Jaeger помилка в `order`.
   * Event-driven → замовлення «зависає» у `Placed`, повідомлення чекає в черзі `payments.orders`
     (видно в RabbitMQ → Queues).
   ```bash
   docker compose start payment
   ```
   Замовлення саме доходить до `Completed` — це різниця у відновленні після помилок (завдання 2 лаби 3).
7. Відмова складу: Ноутбук × 3 (на складі лише 2) → `Cancelled`, причина «Немає товару…».
8. Швидкий прогін усіх сценаріїв одним скриптом (за бажанням): `bash scripts/demo.sh`.

### Порівняння розмірів образів (лаба 4, завдання 5)

```bash
bash scripts/compare-sizes.sh
```

Скрипт збирає Order.Service двічі — `docker/Dockerfile.single-stage` (SDK у фінальному образі) і
`Shop.Producer.API/Dockerfile` (multi-stage) — і друкує таблицю розмірів. Це скріншот для звіту.
Орієнтовно: single-stage ≈ 1 ГБ, multi-stage ≈ 220–250 МБ.

### Зупинка

```bash
docker compose down        # зупинити й видалити контейнери
docker compose down -v     # додатково видалити томи
```

## Якщо щось не піднялось

| Симптом | Що робити |
|---|---|
| Помилка під час `docker compose up --build` (CS…, NU…) | скопіюйте текст помилки — виправимо |
| Сервіс у `Restarting` | `docker compose logs <сервіс>` |
| У UI порожній список товарів | зачекайте ~20 с після старту, оновіть сторінку; перевірте `docker ps` |
| У Jaeger немає сервісів | зробіть кілька замовлень, оновіть сторінку Jaeger |
| Порт зайнятий | змініть ліву частину в `ports:` у `docker-compose.yml` |

## Примітки

* Event Store, Read Model, склад і журнал оплат зберігаються **в пам'яті** (як у лабі 2) — після
  перезапуску контейнера очищаються. RabbitMQ зберігає durable-черги на томі.
* Перші три метрики затримки в `docs/REPORT_NOTES.md` — орієнтовні; у звіт ставте власні виміри з UI/Jaeger.
"# ShopMicroServices" 
