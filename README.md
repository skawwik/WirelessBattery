# WirelessBattery

Заряд беспроводных мышек, клавиатур, геймпадов и наушников для Windows.

Окно со списком устройств и значок в трее с самым низким зарядом. Обновление раз в минуту, предупреждение на 20%. Закрытое окно продолжает работать в трее, полный выход и автозапуск в меню значка.

## Что читается

Около 1500 кодов мышек, клавиатур, геймпадов, наушников и приёмников: Logitech, Razer, SteelSeries, HyperX, Corsair, ASUS ROG, Pulsar, LAMZU, ATK/VXE/VGN, Attack Shark, AJAZZ, AULA, MCHOSE, Rapoo, Keychron, Glorious, Redragon, JBL, Sony, 8BitDo, GameSir, Flydigi, Xbox, PlayStation, AirPods и другие. По Bluetooth подходит любое устройство, заряд которого знает Windows.

Полный список: [engine/DEVICES.md](engine/DEVICES.md), поиск по названию или коду: https://batteryhub.dev/devices-list. Там же раздел «Unsupported devices»: устройства, которые заряд не отдают или протокол которых никому не известен.

Устройство, которое Windows видит, а заряд неизвестен, показывается с пометкой «нет данных».

## Как устроено

- `src/`: окно, трей, предупреждения, отчёт. C# 5, компилятор есть в каждой Windows.
- `engine/`: чтение заряда. Отдельная программа на драйверах открытого проекта BatteryHub, лицензия GPL-3.0, подробности в [engine/README.md](engine/README.md).

Программа сама в интернет не выходит. Рядом с `WirelessBattery.exe` должна лежать папка `engine`.

## Неизвестное устройство

Кнопка «Скопировать отчёт» даёт названия и коды моделей, без адресов и серийных номеров. По ним ищется протокол.

## Сборка

```cmd
engine\build.cmd
build.cmd
test.cmd
```

Для `engine\build.cmd` нужны Rust и Visual Studio Build Tools. Готовая сборка есть в GitHub Actions, артефакт `WirelessBattery`.
