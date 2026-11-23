# LOGIYGames Systems Coordinator

Лёгкая событийная система ограничений для Unity. Каждый `RestrictionCoordinator` обслуживает одного персонажа и владеет собственными runtime-потоками событий для restriction-каналов. `RestrictionChannel` — только общий ScriptableObject-идентификатор категории: он не содержит C# events и не хранит состояние персонажей.

## Возможности

- `RestrictionChannel` — ScriptableObject-идентификатор категории, например `Movement`, `Building` или `Combat`.
- `RestrictionChannelEvents` — runtime event stream для одного канала в рамках одного координатора. Содержит `OnBlocked`, `OnUnblocked` и `OnInterrupted`.
- `RestrictionProfile` — ScriptableObject с каналами длительной блокировки и одноразового прерывания.
- `RestrictionCoordinator` — владелец состояния и локальных event streams конкретного персонажа.
- `RestrictionHandle` — `IDisposable`-токен, снимающий только ограничения, применённые одним вызовом `Apply`.
- Reference counting: `OnBlocked` срабатывает при первом блокере, `OnUnblocked` — после снятия последнего.
- `OnInterrupted` срабатывает при каждом применении профиля, где указан соответствующий канал.
- Один и тот же channel asset безопасно используется любым количеством персонажей: потоки событий не пересекаются.
- Изолированная рассылка, очередь re-entrant уведомлений, обработка исключений подписчиков.
- Примеры применения стана, управления UI и обработки прерывания.
- XML-документация API и EditMode-тесты.

## Требования

- Unity 2021.3 или новее.
- Unity Test Framework нужен только для запуска EditMode-тестов.

## Установка

1. Распакуйте архив в проект или используйте репозиторий как UPM-пакет.
2. Откройте `Window > Package Manager`.
3. Нажмите `+` → `Add package from disk...`.
4. Выберите `package.json` пакета.

`package.json` скопирован из предоставленного файла без изменений.

## Быстрый старт

1. Создайте channel assets через `Create > LOGIYGames > Gameplay > Restrictions > Channel`.
2. Создайте профиль через `Create > LOGIYGames > Gameplay > Restrictions > Profile` и заполните `Blocked Channels` / `Interrupted Channels`.
3. Добавьте `RestrictionCoordinator` на GameObject каждого персонажа.
4. Система персонажа получает локальный поток и подписывается на нужные события:

```csharp
using LOGIYGames.Core.Gameplay.Restrictions;
using UnityEngine;

public sealed class MovementRestrictions : MonoBehaviour
{
    [SerializeField] private RestrictionCoordinator coordinator;
    [SerializeField] private RestrictionChannel movementChannel;

    private RestrictionChannelEvents movementEvents;

    private void OnEnable()
    {
        movementEvents = coordinator.GetChannelEvents(movementChannel);
        movementEvents.OnBlocked += HandleBlocked;
        movementEvents.OnUnblocked += HandleUnblocked;

        // Сначала подписаться, затем синхронизировать состояние.
        SetMovementEnabled(!coordinator.IsBlocked(movementChannel));
    }

    private void OnDisable()
    {
        if (movementEvents == null)
            return;

        movementEvents.OnBlocked -= HandleBlocked;
        movementEvents.OnUnblocked -= HandleUnblocked;
        movementEvents = null;
    }

    private void HandleBlocked(RestrictionEvent e) => SetMovementEnabled(false);
    private void HandleUnblocked(RestrictionEvent e) => SetMovementEnabled(true);

    private void SetMovementEnabled(bool enabled)
    {
        // Передайте состояние своей movement state machine / input controller.
    }
}
```

5. Эффект, например стан, применяет профиль и сохраняет handle:

```csharp
private RestrictionHandle stunHandle;

public void ApplyStun()
{
    stunHandle = coordinator.Apply(stunProfile, this);
}

public void RemoveStun()
{
    stunHandle?.Dispose();
    stunHandle = null;
}
```

## Изоляция событий

`RestrictionChannel` не является глобальной шиной событий. Он только идентифицирует категорию. Вызов `GetChannelEvents(channel)` возвращает runtime-поток, принадлежащий конкретному `RestrictionCoordinator`:

```csharp
var actorAEvents = actorACoordinator.GetChannelEvents(movementChannel);
var actorBEvents = actorBCoordinator.GetChannelEvents(movementChannel);

// actorAEvents и actorBEvents — разные объекты.
```

Поэтому подписчики персонажа A не получают события персонажа B, даже если оба используют один и тот же ScriptableObject `Movement`. В `RestrictionEvent` нет ссылки на координатор или персонажа: область действия уже определяется тем runtime-потоком, на который подписалась система.

## Семантика событий

- `OnBlocked`: канал перешёл из незаблокированного в заблокированное состояние. Событие приходит один раз при переходе счётчика блокировок `0 -> 1`.
- `OnUnblocked`: последняя блокировка канала снята, переход `1 -> 0`.
- `OnInterrupted`: одноразовый сигнал при каждом `Apply`, если канал присутствует в `Interrupted Channels`. Не меняет счётчик блокировок.

Если два эффекта одновременно блокируют `Movement`, второй не вызывает повторный `OnBlocked`. Снятие первого эффекта не вызывает `OnUnblocked`; событие приходит после снятия второго.

## Примеры

Папка `Samples~/BasicIntegration` содержит:

- `StunEffectExample` — применяет и снимает профиль ограничения.
- `RestrictionChannelSubscriberExample` — локально подписывается на канал и меняет `CanvasGroup` UI.
- `InterruptionSubscriberExample` — получает запрос на прерывание и отменяет собственную операцию.

## Тесты

EditMode-тесты расположены в `Tests/Editor`. Установите Unity Test Framework и запустите тесты через `Window > General > Test Runner` → EditMode.

## Namespace

`LOGIYGames.Core.Gameplay.Restrictions`

## Документация

- [Архитектура](Documentation~/architecture.md)
- [Настройка и использование](Documentation~/setup-and-usage.md)
- [API Reference](Documentation~/api.md)
- [Оглавление](Documentation~/index.md)
