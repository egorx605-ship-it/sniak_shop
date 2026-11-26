# Деплой Sneakers Shop

ASP.NET Core 11 (MVC) + PostgreSQL 18. Схема и демо-данные лежат в `Data/seed.sql`:
приложение само применяет их, если база пустая.

> **Layero не подходит.** Его рантаймы — только Node.js, Python и статика.
> .NET-процесс там запустить нельзя, поэтому деплой и не получался.

## Вариант 1 — Render (бесплатно, карта не нужна)

1. Зарегистрируйтесь на [render.com](https://render.com) через GitHub:
   **Get Started → GitHub → Authorize Render**.
2. Dashboard → **New** → **Blueprint**.
3. Выберите репозиторий `egorx605-ship-it/sniak_shop` (ветка `main`) → **Apply**.

Render по `render.yaml` создаст web-сервис и PostgreSQL, сам подставит `DATABASE_URL`.
При первом запуске приложение создаст таблицы и загрузит демо-данные.
Сайт будет доступен по адресу вида `https://sneakers-shop.onrender.com`.

Ограничения бесплатного плана:

- сервис засыпает через 15 минут без запросов, первый запрос после сна — около минуты;
- бесплатная база удаляется через 30 дней после создания (данные можно пересоздать);
- 750 часов работы в месяц на бесплатные сервисы.

### Если база истекла (через 30 дней)

`Dashboard → Databases → sneakers-db → Upgrade` или создайте новую бесплатную базу
и поменяйте `DATABASE_URL` у сервиса (`Environment → DATABASE_URL`).
Таблицы и демо-данные приложение создаст заново.

## Вариант 2 — VPS + Docker

Нужен сервер с Ubuntu 22.04/24.04 (1–2 ГБ RAM), серверы в РФ — Timeweb, Beget, Aeza, VDSina и т. п.

```bash
curl -fsSL https://get.docker.com | sh
sudo usermod -aG docker $USER   # перелогиниться, чтобы работать без sudo

git clone https://github.com/egorx605-ship-it/sniak_shop.git
cd sniak_shop
```

### Быстрый запуск по IP

```bash
docker compose up -d --build
```

Сайт: `http://<IP сервера>:8080`

### Домен и HTTPS (Caddy)

```bash
cp .env.example .env
nano .env        # задайте DB_PASSWORD и DOMAIN
docker compose -f docker-compose.yml -f docker-compose.https.yml up -d --build
```

A-запись домена должна указывать на сервер, порты 80 и 443 — быть открыты.
Caddy сам получит сертификат Let's Encrypt. Требуется Docker Compose 2.24+.

## Вход в панели

| Логин     | Роль                       |
|-----------|----------------------------|
| `admin`   | Администратор              |
| `manager` | Менеджер                   |
| `user`    | Авторизованный пользователь |

Пароля нет — вход по логину. Панели: `/Admin` и `/Manager`.

## Обслуживание

```bash
docker compose logs -f web      # логи сайта
docker compose logs -f db       # логи базы
docker compose up -d --build    # пересобрать после git pull
docker compose down             # остановить (данные сохраняются)
docker compose down -v          # остановить и удалить базу (seed применится заново)
```

База лежит в named-томе `pgdata`. Проверка живости: `curl http://localhost:8080/healthz` → `ok`.

## Переменные окружения

| Переменная | Назначение |
|---|---|
| `DATABASE_URL` | `postgres://user:pass@host:port/db` — приоритетнее строки из `appsettings.json` |
| `ConnectionStrings__DefaultConnection` | обычная строка Npgsql (используется в compose) |
| `PORT` | порт, если его задаёт площадка (Render, Heroku) |
| `DB_PASSWORD` | пароль PostgreSQL для compose |
| `DOMAIN` | домен для Caddy |