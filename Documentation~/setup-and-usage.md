# Настройка и использование

## 1. Создание каналов

В Project Window выберите `Create > LOGIYGames > Gameplay > Restrictions > Channel`. Создайте категории, которые имеют смысл для проекта:

- `Movement`
- `Interaction`
- `Building`
- `Mounting`
- `Combat`
- `Abilities`
- `Casting`
- `Death`

Канал — только ScriptableObject-идентификатор. Один и тот же ассет можно использовать на Player и на любом количестве AI.

## 2. Создание профиля ограничения

Выберите `Create > LOGIYGames > Gameplay > Restrictions > Profile`.

- В `Blocked Channels` добавьте категории, которые должны быть заблокированы до снятия handle.
- В `Interrupted Channels` добавьте категории, которым нужно отправлять одноразовый сигнал при каждом применении профиля.

Канал может одновременно присутствовать в обоих списках: он получит `OnInterrupted` при применении и `OnBlocked` при первом переходе в заблокированное состояние.

Пример профиля `Stun`:

| Blocked Channels | Interrupted Channels |
|---|---|
| Movement | Movement |
| Interaction | Building |
| Building | Mounting |
| Mounting | Combat |
| Combat | Abilities |
| Abilities | |

Набор зависит от игры. Если отбрасывание должно работать во время стана, заведите отдельный `ForcedMovement` и не добавляйте его в `Blocked Channels` стана.

## 3. Добавление координатора

Добавьте `RestrictionCoordinator` на корневой GameObject каждого персонажа. Один coordinator обслуживает ровно одного персонажа. Channel assets и профили могут быть общими.

## 4. Подписка системы на события

Каждая система получает runtime-поток через координатор своего персонажа:

```csharp
using LOGIYGames.Core.Gameplay.Restrictions;
using UnityEngine;

public sealed class MovementRestrictionListener : MonoBehaviour
{
    [SerializeField] private RestrictionCoordinator coordinator;
    [SerializeField] private RestrictionChannel movementChannel;

    private RestrictionChannelEvents movementEvents;

    private void OnEnable()
    {
        if (coordinator == null || movementChannel == null)
            return;

        movementEvents = coordinator.GetChannelEvents(movementChannel);
        movementEvents.OnBlocked += HandleBlocked;
        movementEvents.OnUnblocked += HandleUnblocked;

        // Subscribe first, then synchronize in case the channel is already blocked.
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
        // Delegate to the movement state machine / input controller.
    }
}
```

Не нужно фильтровать `RestrictionEvent` по `Coordinator` или `Actor`: `RestrictionChannelEvents` уже локален для персонажа.

Для UI используйте тот же подход. Например, изменяйте `CanvasGroup.alpha`, `interactable` и `blocksRaycasts`, чтобы скрыть интерфейс и запретить ввод, но не деактивировать GameObject самого подписчика. Если вы отключаете UI-root целиком, расположите listener вне этого root либо отдельно восстановите подписку при активации.

## 5. Применение внешнего эффекта

```csharp
using LOGIYGames.Core.Gameplay.Restrictions;
using UnityEngine;

public sealed class StunEffect : MonoBehaviour
{
    [SerializeField] private RestrictionCoordinator coordinator;
    [SerializeField] private RestrictionProfile stunProfile;

    private RestrictionHandle handle;

    public void Apply()
    {
        if (handle != null && handle.IsActive)
            return;

        handle = coordinator.Apply(stunProfile, this);
    }

    public void Remove()
    {
        handle?.Dispose();
        handle = null;
    }

    private void OnDisable() => Remove();
}
```

`Apply` не проверяет совместимость с текущими действиями. Внешнее воздействие (стан, смерть, катсцена) должно применяться независимо от текущего занятия персонажа.

## 6. Обработка прерывания

```csharp
private RestrictionChannelEvents castingEvents;

private void OnEnable()
{
    castingEvents = coordinator.GetChannelEvents(castingChannel);
    castingEvents.OnInterrupted += HandleCastingInterrupted;
}

private void OnDisable()
{
    if (castingEvents == null)
        return;

    castingEvents.OnInterrupted -= HandleCastingInterrupted;
    castingEvents = null;
}

private void HandleCastingInterrupted(RestrictionEvent e)
{
    CancelCurrentCast();
}
```

`OnInterrupted` — сигнал, а не автоматическое прерывание. Система-владелец должна остановить анимацию, корутину, async-операцию или транзакцию безопасным для неё способом.

## 7. Несколько источников блокировки

Если стан и катсцена одновременно блокируют `Movement`, `OnBlocked` придёт один раз. Снятие стана не вызовет `OnUnblocked`, пока активна катсцена. `OnUnblocked` придёт после освобождения последнего handle.

## 8. Изоляция одинаковых каналов

```csharp
RestrictionChannelEvents playerMovement = playerCoordinator.GetChannelEvents(movementChannel);
RestrictionChannelEvents enemyMovement = enemyCoordinator.GetChannelEvents(movementChannel);

// Это два независимых runtime event streams, несмотря на общий Movement asset.
```

Подписчики Player не получают события AI и наоборот. Сам `RestrictionChannel` не содержит делегатов.

## 9. Очистка и тесты

`RestrictionCoordinator.OnDisable` снимает все активные блокировки и отправляет локальные `OnUnblocked` с `IsReset == true`. Подписки сохраняются при временном отключении координатора; при уничтожении координатора все делегаты очищаются.

EditMode-тесты находятся в `Tests/Editor`. Установите Unity Test Framework, откройте `Window > General > Test Runner` и запустите EditMode tests.
