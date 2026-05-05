# ПКС — Контрольная работа №4

Два ASP.NET Core 9 MVC-приложения с EF Core (SQLite).

## Состав решения

### TouristGuide ([4.md](4.md))
Туристический путеводитель: список городов, поиск, страница города со списком достопримечательностей, страница достопримечательности с часами работы и стоимостью.

- Модели: `City`, `Attraction`
- Контроллеры: `CitiesController`, `AttractionsController`
- EF Core SQLite, начальные данные (Москва, Санкт-Петербург, Казань) с фотографиями из Wikimedia Commons
- Поиск по названию **и** региону, регистронезависимый (включая кириллицу)

### ProductionManagement ([5.md](5.md))
Интерактивная система управления производством.

- Модели по спецификации: `Product`, `Material`, `ProductMaterial`, `ProductionLine`, `WorkOrder`
- Панели: материалы, продукты, заказы, линии (с очередью и кнопкой запуска следующего заказа)
- REST API (полный набор из ТЗ):
  - `GET /api/materials?low_stock=true`, `POST /api/materials`, `PUT /api/materials/{id}/stock` (дельта)
  - `GET /api/products?category=`, `GET /api/products/{id}/materials`, `POST /api/products`
  - `GET /api/lines?available=true`, `PUT /api/lines/{id}/status`, `GET /api/lines/{id}/schedule`
  - `GET /api/orders?status=active&date=today`, `POST /api/orders`, `PUT /api/orders/{id}/progress`, `GET /api/orders/{id}/details`
  - `POST /api/calculate/production`
- Расчёт времени производства: `(Quantity × TimePerUnit) / Efficiency`
- Контроль материалов: проверка при создании заказа, списание при запуске (Serializable transaction), возврат остатка при отмене

## Запуск

```bash
# Туристический путеводитель — http://localhost:5081/
cd TouristGuide && dotnet run

# Управление производством — http://localhost:5082/
cd ProductionManagement && dotnet run
```

База SQLite создаётся автоматически и заполняется начальными данными при первом запуске.
