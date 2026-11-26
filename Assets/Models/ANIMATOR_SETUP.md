# 🎬 Настройка Animator Controller в Unity

## Структура файлов моделей

```
Assets/Models/
├── Player/
│   └── characterMedium_protagonist.fbx   ← модель игрока
├── Enemies/
│   └── characterMedium_survivor.fbx      ← модель врага
└── Animations/
    ├── Mixamo/
    │   ├── Idle.fbx    ← Breathing Idle (Mixamo)
    │   ├── Run.fbx     ← Running (Mixamo)
    │   └── Death.fbx   ← Dying Backwards (Mixamo)
    ├── protagonist_idle.fbx   ← Kenney built-in
    ├── protagonist_run.fbx    ← Kenney built-in
    └── survivor_idle.fbx      ← Kenney built-in
```

---

## 🔧 Шаг 1 — Настройка Import Settings для FBX

Для каждого **анимационного** FBX (`Idle.fbx`, `Run.fbx`, `Death.fbx`):
1. Выдели файл в Project окне
2. В Inspector → вкладка **Rig**:
   - Animation Type: `Humanoid`
   - Avatar Definition: `Create From This Model`
3. В Inspector → вкладка **Animation**:
   - Поставь галочку **Loop Time** для Idle и Run
   - НЕ ставь Loop для Death
4. Нажми **Apply**

Для **модели** (`characterMedium_protagonist.fbx`):
1. Inspector → **Rig** → `Humanoid` → `Create From This Model` → Apply

---

## 🔧 Шаг 2 — Создать Animator Controller

1. ПКМ в папке `Assets/` → `Create → Animator Controller`
2. Назови `PlayerAnimator` (и отдельно `EnemyAnimator`)
3. Дважды щёлкни — откроется **Animator** окно

### Создать параметры (левая панель → Parameters):
| Имя | Тип |
|-----|-----|
| `IsRunning` | Bool |
| `IsDead` | Bool |
| `Attack` | Trigger |

### Создать состояния (ПКМ на поле → Create State):
| State | Clip |
|-------|------|
| `Idle` (Entry по умолчанию) | `Idle.fbx → Take 001` |
| `Run` | `Run.fbx → Take 001` |
| `Death` | `Death.fbx → Take 001` |

### Переходы (стрелки):
- **Idle → Run**: условие `IsRunning = true`
- **Run → Idle**: условие `IsRunning = false`
- **Any State → Death**: условие `IsDead = true` *(ПКМ → Make Transition из Any State)*

Для всех переходов снять галочку **Has Exit Time** и поставить **Transition Duration = 0.1**

---

## 🔧 Шаг 3 — Собрать Prefab врага

1. Перетащи `characterMedium_survivor.fbx` на сцену
2. Добавь компоненты:
   - `EnemyOrc.cs` (или нужный тип)
   - `CharacterAnimator.cs`
   - `CapsuleCollider` (IsTrigger = true)
   - `Rigidbody` (Is Kinematic = true, Freeze Rotation = все оси)
3. В поле **Animator Controller** укажи `EnemyAnimator`
4. Tag = `Enemy`
5. Сохрани как Prefab в `Assets/Prefabs/Enemies/`

---

## 🔧 Шаг 4 — Собрать Prefab игрока

1. Перетащи `characterMedium_protagonist.fbx` на сцену
2. Добавь компоненты:
   - `PlayerController.cs`
   - `PlayerShooter.cs`
   - `PlayerHealth.cs`
   - `CharacterAnimator.cs`
   - `CapsuleCollider`
   - `Rigidbody` (Is Kinematic = true)
3. Создай дочерний объект `FirePoint` на уровне "оружия/рук"
4. Tag = `Player`
5. В поле **Animator Controller** укажи `PlayerAnimator`
6. Сохрани как Prefab в `Assets/Prefabs/`
