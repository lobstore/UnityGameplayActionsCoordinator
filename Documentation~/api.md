# API Reference

Namespace: `LOGIYGames.Core.Gameplay.Restrictions`

## `RestrictionChannel : ScriptableObject`

Ассет-идентификатор категории ограничения. Не имеет runtime events или actor state.

Создание: `Create > LOGIYGames > Gameplay > Restrictions > Channel`.

## `RestrictionChannelEvents`

Runtime event stream, принадлежащий одному `RestrictionCoordinator` для одного `RestrictionChannel`.

| Member | Description |
|---|---|
| `Channel` | Канал-ассет, которому соответствует этот поток. |
| `OnBlocked` | Событие первого перехода в заблокированное состояние (`0 -> 1`). |
| `OnUnblocked` | Событие снятия последней блокировки (`1 -> 0`). |
| `OnInterrupted` | Одноразовое событие при каждом применении профиля с данным каналом в `InterruptedChannels`. |

Конструктор и методы публикации событий внутренние. Подписка и отписка выполняются через C# events. Не создавайте этот класс вручную.

## `RestrictionProfile : ScriptableObject`

| Member | Description |
|---|---|
| `BlockedChannels` | Каналы, блокируемые на время жизни handle. |
| `InterruptedChannels` | Каналы, получающие interrupt-сигнал при каждом `Apply`. |

Создание: `Create > LOGIYGames > Gameplay > Restrictions > Profile`.

## `RestrictionCoordinator : MonoBehaviour`

Один экземпляр на персонажа.

| Member | Description |
|---|---|
| `ActiveHandleCount` | Число активных restriction handles. |
| `GetChannelEvents(RestrictionChannel channel)` | Возвращает устойчивый runtime event stream для этого канала в рамках данного координатора. Для другого координатора тот же ассет создаёт другой поток. |
| `Apply(RestrictionProfile profile, object source = null)` | Применяет профиль и возвращает handle. Внешние эффекты применяются без проверки текущего состояния действий. |
| `IsBlocked(RestrictionChannel channel)` | Проверяет, заблокирован ли канал хотя бы одним активным handle. |
| `GetBlockCount(RestrictionChannel channel)` | Возвращает количество активных handle, блокирующих канал. |
| `ClearAll()` | Снимает все активные ограничения, инвалидирует handles и публикует `OnUnblocked` для заблокированных каналов. |

### `GetChannelEvents`

```csharp
RestrictionChannelEvents GetChannelEvents(RestrictionChannel channel)
```

Повторный вызов с тем же ассетом на одном координаторе возвращает тот же экземпляр `RestrictionChannelEvents`. Вызов на другом координаторе возвращает отдельный экземпляр. `channel == null` вызывает `ArgumentNullException`. Вызов после уничтожения координатора вызывает `InvalidOperationException`.

### `Apply`

```csharp
RestrictionHandle Apply(RestrictionProfile profile, object source = null)
```

Сначала обновляет runtime-состояние блокировок, затем ставит уведомления в очередь. Interrupt-уведомления ставятся перед blocked-переходами. Профиль может содержать повторяющиеся и null channel references: повторы схлопываются, null пропускаются. `profile == null` вызывает `ArgumentNullException`; вызов на выключенном/уничтоженном координаторе вызывает `InvalidOperationException`.

### `IsBlocked` и `GetBlockCount`

Эти методы относятся только к данному персонажу. `channel == null` вызывает `ArgumentNullException`.

### `ClearAll`

Безопасен при повторном вызове. При `OnDisable` автоматически очищает ограничения, но сохраняет event subscriptions, чтобы компонент мог быть включён снова. При `OnDestroy` дополнительно очищает делегаты и освобождает локальные event streams.

## `RestrictionHandle : IDisposable`

| Member | Description |
|---|---|
| `Id` | Уникальный идентификатор применения внутри координатора. |
| `Profile` | Применённый профиль. |
| `Source` | Необязательный объект-источник. |
| `IsActive` | Активен ли handle в координаторе. |
| `Dispose()` | Снимает вклад этого handle. Повторный вызов безопасен. |

## `RestrictionEvent`

Неизменяемый payload событий.

| Member | Description |
|---|---|
| `Channel` | Канал, по которому отправлено событие. |
| `Profile` | Профиль-источник события; null при `ClearAll`. |
| `Source` | Объект, переданный в `Apply`. |
| `HandleId` | ID handle; 0 при coordinator reset. |
| `IsReset` | True, если событие `OnUnblocked` было создано `ClearAll`. |

Событие намеренно не содержит `Coordinator` или `Actor`: подписка идёт через actor-local `RestrictionChannelEvents`, поэтому фильтрация не нужна.
