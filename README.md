# TruckFlow

Веб-застосунок для обліку вантажоперевезень логістичної компанії (навчальний проєкт, виробнича практика).

## Можливості

- клієнти, перевізники, водії та транспортні засоби;
- замовлення на перевезення, рейси, документи та вкладення;
- калькулятор вартості рейсу (Trip Calculator);
- панель аналітики, звіти та експорт у CSV;
- завдання, профілі користувачів і журнал дій;
- автентифікація та рольовий доступ (ASP.NET Core Identity).

## Технології

- C# / .NET 10, ASP.NET Core MVC, Razor Views
- Entity Framework Core 10 + Npgsql, PostgreSQL 16
- Bootstrap 5, HTML/CSS/JavaScript
- xUnit для тестів
- Docker / Docker Compose

## Запуск

```bash
# 1. Підняти PostgreSQL
docker compose up -d postgres

# 2. Відновити залежності та запустити застосунок
dotnet restore
dotnet run
```

Застосунок буде доступний за адресою `http://localhost:5180`.

Рядок підключення змінюється у `appsettings.json` (`ConnectionStrings:DefaultConnection`).

## Структура

- `Controllers/` — MVC-контролери
- `Models/` — доменні моделі та view-моделі
- `Data/` — контекст EF Core та ініціалізація бази
- `Services/` — бізнес-логіка
- `Views/` — Razor-шаблони
- `TruckFlow.Tests/` — юніт-тести

## Звіт

Матеріали звіту з практики та скрипти для його збірки знаходяться у каталозі `Звіт/`.
