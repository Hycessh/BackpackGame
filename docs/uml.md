# Диаграммы UML

[Описание проекта](../README.md)

## Диаграмма классов

![Диаграмма классов Model и View](classes.svg)

<details>
<summary>Исходник Mermaid</summary>


```mermaid
classDiagram
    direction TB
    namespace View {
        class MainForm {
            -GameModel game
            -GameRenderer renderer
            -GameSounds sounds
            -Timer timer
            +MainForm()
            -TickFrame()
            #OnPaint(PaintEventArgs e)
            #OnMouseUp(MouseEventArgs e)
        }
        class GameRenderer {
            -GameModel game
            -SpriteStore sprites
            -Graphics g
            -Point mouse
            +Update(GameModel model, float dt, CombatEvent[] events)
            +Draw(...)
            +Dispose()
        }
        class GameSounds {
            -MediaPlayer music
            -MediaPlayer voice
            +bool Enabled
            +Toggle()
            +Update(GameModel game, CombatEvent[] events, float dt)
            +Dispose()
        }
    }
    namespace Model {
        class GameModel {
            +Phase Phase
            +Fighter Hero
            +Fighter Enemy
            +int Wave
            +bool Paused
            +Start()
            +Fight()
            +Update(float dt)
            +Choose(Perk perk)
            +TogglePause()
        }
        class Fighter {
            +int Hp
            +int MaxHp
            +int Armor
            +int Poison
            +Backpack Bag
            +Reset()
            +Update(float dt, Fighter target)
            +TakeDamage(int amount, Effect kind)
            +AddPerk(Perk perk)
        }
        class Backpack {
            +int Width
            +int Height
            +IReadOnlyList~PlacedItem~ Items
            +At(int x, int y) PlacedItem
            +TryPlace(PlacedItem item, int x, int y, bool rotated) bool
            +Rotate(PlacedItem item) bool
            +Remove(PlacedItem item) bool
            +Neighbors(PlacedItem item) IEnumerable~PlacedItem~
        }
        class PlacedItem {
            +ItemData Data
            +int X
            +int Y
            +bool Rotated
            +float Charge
            ~Place(Backpack bag, int x, int y, bool rotated)
        }
        class ItemData {
            +string Id
            +string Name
            +int Width
            +int Height
            +float Cooldown
        }
        class CraftSystem {
            +IReadOnlyList~Recipe~ Recipes
            +FindPairs(Backpack bag) IEnumerable~CraftPair~
            +TryCraft(Backpack bag, PlacedItem a, PlacedItem b) bool
        }
    }
    MainForm *-- GameModel
    MainForm *-- GameRenderer
    MainForm *-- GameSounds
    GameRenderer ..> GameModel
    GameSounds ..> GameModel
    GameModel "1" *-- "2" Fighter
    GameModel ..> CraftSystem
    CraftSystem ..> Backpack
    Fighter "1" *-- "1" Backpack
    Backpack o-- "0..*" PlacedItem
    PlacedItem --> "1" ItemData
```

</details>

Форма создаёт модель и вызывает её методы. Рюкзак хранит ссылки на предметы. При переносе в запас экземпляр `PlacedItem` сохраняется. Несколько экземпляров могут ссылаться на одно описание `ItemData`.

В диаграмме сокращена сигнатура `Draw`. Знаки `+`, `-`, `#` и `~` обозначают соответственно public, private, protected и internal. У `ItemData` и `PlacedItem` нет собственных публичных методов управления рюкзаком. Размещение выполняет `Backpack`.

## Диаграмма состояний

В коде перечисление называется `Phase`. Пауза меняет флаг `Paused` и сохраняет текущую фазу. Внутри каждой из трёх фаз с паузой показаны оба значения флага.

```mermaid
stateDiagram-v2
    [*] --> Menu
    Menu --> Prep : Start()

    state Prep {
        [*] --> Preparing
        state "Подготовка" as Preparing
        state "Пауза" as PrepPaused
        Preparing --> PrepPaused : TogglePause()
        PrepPaused --> Preparing : TogglePause()
        PrepPaused --> Preparing : UndoPurchases()
    }

    state Battle {
        [*] --> Fighting
        state "Автобой" as Fighting
        state "Пауза" as BattlePaused
        Fighting --> BattlePaused : TogglePause()
        BattlePaused --> Fighting : TogglePause()
    }

    state Reward {
        [*] --> Choosing
        state "Выбор умения" as Choosing
        state "Пауза" as RewardPaused
        Choosing --> RewardPaused : TogglePause()
        RewardPaused --> Choosing : TogglePause()
    }

    Prep --> Battle : Fight()
    Battle --> Reward : Finish() после победы в комнатах 1–4
    Battle --> Victory : Finish() после победы над боссом, без награды
    Battle --> Defeat : Finish() при гибели героя
    Battle --> Defeat : Update() при TimedOut
    Reward --> Prep : Choose(perk)
    Prep --> Menu : Menu() из паузы
    Battle --> Menu : Menu() из паузы
    Reward --> Menu : Menu() из паузы
    Victory --> Prep : Start()
    Defeat --> Prep : Start()
    Victory --> Menu : Menu()
    Defeat --> Menu : Menu()
```

`Fight()` выполняет крафт и проверяет, может ли герой нанести урон. Если подходящих предметов нет, фаза остаётся прежней. `Choose()` принимает только предложенное умение. Обе команды заблокированы на паузе.

После гибели бойца `Update()` отводит 0,85 секунды на анимацию и вызывает `Finish()`. Если через 45 секунд боя оба бойца живы, `Update()` сразу переводит игру в `Defeat`. Из `Victory` и `Defeat` метод `Start()` начинает новый поход с первой комнаты.
