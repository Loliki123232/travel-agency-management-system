# Travel Agency Management System

WPF-приложение на C# / .NET 11, PostgreSQL, Entity Framework Core.

## Требования

- Windows 10/11;
- .NET 11 SDK;
- Docker Desktop с Docker Compose;
- Visual Studio 2022/2026 с workload .NET Desktop Development (WPF).

## Первый запуск

1. Скопируйте `.env.example` в `.env` и задайте надёжный `POSTGRES_PASSWORD`.
2. Соберите и проверьте решение:

   ```powershell
   dotnet restore .\TravelAgencyManagementSystem.sln
   dotnet build .\TravelAgencyManagementSystem.sln
   dotnet test .\TravelAgencyManagementSystem.sln
   ```

3. Запустите приложение из PowerShell командой:

   ```powershell
   .\run.ps1
   ```

   Скрипт читает настройки из `.env`, использует уже существующий контейнер `travel-agency-postgres` (если он есть), иначе создаёт новый, и передаёт WPF-приложению строку подключения. Либо задайте `ConnectionStrings__DefaultConnection` вручную и используйте `dotnet run`.

При старте приложение применяет EF Core миграции и заполняет каталог демонстрационными отелями и транспортом. Не удаляйте Docker volume `postgres_data`, если хотите сохранить данные.

## Администратор

Зарегистрируйте обычную учётную запись, затем назначьте ей права администратора в PostgreSQL:

```sql
UPDATE public."Customers" SET "IsAdmin" = TRUE WHERE "Email" = 'admin@example.com';
```

После изменения выйдите из приложения и войдите снова. Замените email на свой адрес.

## Безопасность способов оплаты

Проект хранит только маску карты (последние четыре цифры), имя держателя и срок действия. Не вводите полный номер карты или CVV. Реальные платежи не выполняются.

## Внешние сервисы

Расстояние запрашивается через Nominatim и OSRM. Для OSRM в этой версии используется автомобильный профиль; это приближение для транспорта, не следующая по реальным путям модель для самолётов, поездов и кораблей.

### Восстановление пароля по почте

Добавьте в локальный `.env` параметры `TRAVEL_SMTP_HOST`, `TRAVEL_SMTP_FROM` и при необходимости `TRAVEL_SMTP_USERNAME` и `TRAVEL_SMTP_PASSWORD`. Сервер должен поддерживать STARTTLS. Порт по умолчанию — 587. Для другого порта задайте `TRAVEL_SMTP_PORT`.

Запустите приложение через `run.ps1`. Кнопка «Забыли пароль?» находится на экране входа. Код действует 10 минут. На один код допускается не более пяти попыток. Для каждого аккаунта новый код можно запросить не чаще раза в минуту.
