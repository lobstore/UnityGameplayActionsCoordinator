# Changelog

## 1.0.0

- Переработана архитектура на actor-local event streams.
- `RestrictionChannel` теперь только ScriptableObject-идентификатор и не хранит события.
- Добавлен runtime-класс `RestrictionChannelEvents` с `OnBlocked`, `OnUnblocked` и `OnInterrupted`.
- `RestrictionCoordinator.GetChannelEvents` выдаёт независимый поток для каждой пары coordinator/channel.
- Удалены ссылки на `Coordinator` и `Actor` из `RestrictionEvent`; подписчикам больше не нужна фильтрация по персонажу.
- Сохранены reference counting, handles, обработка re-entrant уведомлений и автоматическая очистка при отключении.
- Обновлены примеры, документация и EditMode-тесты для проверки изоляции двух персонажей.
