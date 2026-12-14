# 4. Перечень модулей системы

| Модуль | Ответственность | Реализация |
|---|---|---|
| Учётные записи | Регистрация, вход, смена известного пароля, восстановление, профиль и роли | `AuthService`, `PasswordResetService`, `ClientRepository`, маршруты `/api/auth` и `/api/clients` |
| Каталоги | Отели, услуги, рейсы, тарифы и фильтры | `HotelRepository`, `TransportRepository`, маршруты `/api/hotels`, `/api/transports` |
| Бронирования | Проверки маршрута и профиля, расчёт цены, отправка и обработка учебной оплаты | `TripService`, `HotelPricingService`, `TransportPricingService`, `TripRepository` |
| Внешние вызовы | Геокодирование, маршруты, SMTP и диагностика отказов | `DistanceService`, `SmtpPasswordResetEmail` |
| Интерфейс | Формы, навигация, отображение каталога, выгрузка отчётов | WPF, MVVM, `AgencyApiClient` |

`RentalModule` и `DeliveryModule` встречались в ранних материалах. Их функции в актуальной модели описаны как бронирования и работа с внешними сервисами.
