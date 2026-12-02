# DP_MC — Cube World

Простой портативный Windows 11 лаунчер-менеджер сборки Minecraft Java 1.12.2 с Forge 14.23.5.2860.

## Возможности v0.1.0

- Независимая папка игры `%LOCALAPPDATA%/DP_MC/instances/CubeWorld-1.12.2`, сохранения и конфигурация не смешиваются с основной установкой.
- Установка оригинального Forge через официальный установщик с проверкой SHA-1.
- Четыре мода из опубликованных релизов, фиксированные версии и SHA-256:
  - [CubeGlider-1.12.2-1.0.0.jar](https://github.com/dpsmpx/CubeGlider-1.12.2/releases/download/v1.0.0/CubeGlider-1.12.2-1.0.0.jar)
  - [cubemove-1.0.0.jar](https://github.com/dpsmpx/CubeGlider-1.12.2/releases/download/cubemove-v1.0.0/cubemove-1.0.0.jar)
  - [Skillful-1.12.2-1.0.0.jar](https://github.com/dpsmpx/CubeGlider-1.12.2/releases/download/skillful-v1.0.0/Skillful-1.12.2-1.0.0.jar)
  - [cwchar-1.0.0.jar](https://github.com/dpsmpx/CubeGlider-1.12.2/releases/download/cwchar-v1.0.0/cwchar-1.0.0.jar)
- Проверка скачанных файлов, повторное использование корректного локального кэша, создание профиля с резервной копией.
- Выбор Java 8 и памяти. DP_MC не запрашивает пароли, токены или собственный аккаунт.
- Официальный Minecraft Launcher выполняет запуск и проверку лицензии. Для ранее авторизованной и загруженной игры доступен его обычный офлайн-режим. DP_MC не подменяет аккаунты и не распространяет Minecraft.

## Использование

1. Скачайте DP_MC.exe из Releases. Программа не требует установки .NET.
2. Установите официальный Minecraft Launcher, войдите в приобретённую игру и один раз запустите Minecraft 1.12.2.
3. Установите Java 8 x64, закройте Minecraft Launcher, откройте DP_MC.
4. Укажите java.exe Java 8 и папку Minecraft. Нажмите «Установить / проверить моды». Если Forge отсутствует, подтвердите Install client в его официальном окне и укажите ту же папку Minecraft.
5. Откройте Minecraft Launcher, выберите профиль **DP_MC · Cube World 1.12.2**, нажмите «Играть». При наличии локально подготовленной лицензионной установки используйте штатный офлайн-режим лаунчера.

В текущей версии запуск из DP_MC открывает официальный лаунчер; нажатие «Играть» остаётся там. Установку Minecraft и вход в аккаунт выполняет официальный лаунчер. Проверка полного сценария на Windows 11 пока требуется.

## Сборка

.NET 10 SDK, Windows:

```powershell
dotnet run --project tests/DP_MC.Tests
dotnet publish src/DP_MC -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o artifacts
```

[Моды](https://github.com/dpsmpx/CubeGlider-1.12.2) · [Релизы DP_MC](https://github.com/dpsmpx/DP_MC/releases)

Неофициальный проект, не связан с Mojang или Microsoft.
