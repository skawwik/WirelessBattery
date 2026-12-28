# engine

`batteryhub-engine.exe` читает заряд. Это драйверы открытой программы [BatteryHub](https://github.com/ferloom/Wireless-Device-Battery-Monitor) (коммит `8b2e98c131a353c89534775769f9c23d821d866a`, версия 3.1), собранные без её окна, обновлений и настроек. Список моделей: [DEVICES.md](DEVICES.md), поиск по нему: https://batteryhub.dev/devices-list.

- `batteryhub-src.tar.gz`: исходники BatteryHub без изменений, кроме готовых файлов дополнений (`addons/dist`) и замеров (`bench`), они для сборки не нужны.
- `stream.rs`: наша точка входа. Строка на вход, список устройств в JSON на выход.
- `build.cmd`: сборка. Готовый файл собирает GitHub Actions.

**Лицензия.** Всё в этой папке под GPL-3.0-or-later (`LICENSE`). WirelessBattery запускает engine отдельным процессом. Кто раздаёт программу другим, должен отдавать и эту папку с исходниками, поэтому они лежат в zip.

**Обновить список устройств.** Заменить архив и `DEVICES.md` на новую версию BatteryHub, поправить коммит здесь.
