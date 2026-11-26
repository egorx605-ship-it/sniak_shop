# Деплой Sneakers Shop

Приложение — ASP.NET Core 11 (MVC) + PostgreSQL 18. Всё упаковано в Docker:
`docker-compose.yml` поднимает базу и сайт, `deploy/init.sql` — схема и демо-данные.

> **Layero не подходит.** Его рантаймы — только Node.js, Python и статика
> (Next.js/SSR, Express, Django и т. п.). .NET-процесс там запустить нельзя,
> кастомный Dockerfile платформа не принимает — поэтому деплой и падал.

## Что нужно

- VPS с Ubuntu 22.04/24.04 (1–2 ГБ RAM хватит), серверы в РФ — Timeweb, Beget, Aeza, VDSina, reg.ru и т. п.
- Домен (необязательно, но с ним будет HTTPS и красивый адрес).

## 1. DNS (если с доменом)

В панели регистратора добавьте A-запись:

```
shop.example.com.  A  <IP сервера>
```

## 2. Docker на сервере

```bash
curl -fsSL https://get.docker.com | sh
sudo usermod -aG docker $USER   # перелогиниться, чтобы работать без sudo
```

## 3. Код

```bash
git clone https://github.com/egorx605-ship-it/sniak_shop.git
cd sniak_shop
```

## 4. Запуск

### Вариант А — быстрый, по IP (без домена)

```bash
docker compose up -d --build
```

Сайт: `http://<IP сервера>:8080`

### Вариант Б — домен и HTTPS (Caddy)

```bash
cp .env.example .env
nano .env        # задайте DB_PASSWORD и DOMAIN
docker compose -f docker-compose.yml -f docker-compose.https.yml up -d --build
```

Caddy сам получит сертификат Let's Encrypt. Сайт: `https://shop.example.com`
(порты 80 и 443 должны быть открыты в файрволе).

## 5. Вход в панели

Данные из `deploy/init.sql`:

| Логин   | Роль                     |
|---------|--------------------------|
| `admin` | Администратор            |
| `manager` | Менеджер               |
| `user`  | Авторизованный пользователь |

Пароля нет — вход по логину. Панели: `/Admin` и `/Manager`.

## 6. Обслуживание

```bash
docker compose logs -f web      # логи сайта
docker compose logs -f db       # логи базы
docker compose up -d --build    # пересобрать после git pull
docker compose down             # остановить (данные сохраняются)
docker compose down -v          # остановить и удалить базу (init.sql выполнится заново)
```

База лежит в named-томе `pgdata`, сайт в образе — код на хосте не нужен.

## Проверка

```bash
curl -fsS http://localhost:8080/healthz   # ok
```
