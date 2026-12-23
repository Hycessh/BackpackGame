# Диаграммы UML

[Описание проекта](../README.md)

## Диаграмма классов

[![Диаграмма классов Model и View](UML.svg)](UML.svg)

[Открыть в полном размере](UML.svg) · [Исходник PlantUML](UML.puml)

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
