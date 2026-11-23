# Результаты работы в рамках изучения курса ООАиП

## Список участников:
ФИТ-241
- Дядченко Дмитрий Константинович
- Иванов Роман Геннадьевич
- Сеткалиев Дамир Мухамедович
- Кондяков Матвей Дмитриевич
## Однопоточный бой в библиотеке

Пример для .NET 8. Каждый вызов `Advance()` выполняет один тик. Команды, поставленные в очередь во время тика, исполняются со следующего тика.

```csharp
using SpaceBattle.Lib;
using SpaceBattle.Lib.Command;

var battle = new Battle("Альфа", "Бета", BattleRules.AmmunitionLimit);
var gun = battle.AddShip("Альфа", new Vector(0, 0), new Vector(0, 0),
    new Angle(0, 8), new Angle(1, 8), missiles: 1);
battle.AddShip("Бета", new Vector(6, 0), new Vector(0, 0),
    new Angle(0, 8), new Angle(1, 8));

battle.Order(gun, "Fire");
while (!battle.Finished) battle.Advance();
// battle.Winner == "Альфа"
```

Для непрерывного движения используй `Start(id, "Move")` и `Stop(id, "Move")`. Разовый приказ `Order(id, "Rotate", -1)` поворачивает в направлении, обратном заданной угловой скорости. Исполнение одного боя последовательно. Разные бои могут обслуживаться разными потоками. Ошибки исполнения приказов за последний тик доступны через `LastTickErrors`.

Сборки учебного IoC включены в `vendor/IoC/`. Из корня репозитория запусти `dotnet test SpaceBattle.sln --settings tests.runsettings`. Примеры сочетания правил и проверки результата собраны в [интеграционных тестах](SpaceBattle.Tests/CommandTests/BattleIntegrationTests.cs).
