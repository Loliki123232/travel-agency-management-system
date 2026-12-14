# 7. Внутренние зависимости

| Проект | Использует | Назначение |
|---|---|---|
| Wpf | Domain, Contracts | Представление и HTTP-клиент |
| Api | Data, Infrastructure, Services, Contracts | HTTP, проверка сеанса, авторизация, DI и миграции |
| Services | Domain, Contracts | Сценарии и интерфейсы репозиториев |
| Data | Domain, Services | EF Core и PostgreSQL |
| Infrastructure | Services, Contracts | HTTP, кэширование и почта |
| Domain, Contracts | Стандартная библиотека .NET | Сущности и контракты |

# 8. Внешние зависимости

- PostgreSQL 17, EF Core и Npgsql для хранения данных.
- Docker Compose для запуска API и PostgreSQL.
- Nominatim для поиска координат и OSRM для автомобильных маршрутов. Сохранённое в каталоге расстояние имеет приоритет.
- SMTP с STARTTLS подключается для восстановления пароля. В базовой конфигурации он отключён.
- xUnit и Testcontainers для проверок. Используются .NET SDK 11 и GitHub Actions.
