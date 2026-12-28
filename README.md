# Market Lab

## Содержимое

- `index.html` — вся программа с исходным HTML, CSS и JavaScript, встроенной библиотекой графиков и демонстрационными данными.
- `Market Lab.exe` — небольшая программа запуска для Windows, без установки. Локальная сборка без цифровой подписи.
- `Launcher.cs`, `MarketLab.ico`, `Build.cmd` — исходник, значок и пересборка запуска на Windows с компилятором .NET Framework 4. Изменения HTML не требуют пересборки.
- `tests/check-indicators.cjs` — локальные проверки формул. Из корня проекта выполните `node tests/check-indicators.cjs`.
- `THIRD_PARTY_NOTICES.txt` — авторство и лицензии компонентов.

## GitHub

Для репозитория загрузите содержимое папки. Для GitHub Pages оставьте `index.html` в корне публикуемой папки. Для скачивания с Windows можно приложить ZIP целиком к релизу. Перед публичным размещением проверьте условия распространения включённых рыночных данных. В проекте нет ключей бирж и для работы они не требуются.

## Компоненты

Market Lab развивает [Forex Replay System](https://github.com/tarcisioallyson/forexreplaysystem) Tarcísio Allyson. Добавлены режимы тренажёра, LIVE, разработки и инструменты для нескольких графиков.

Графики построены на [TradingView Lightweight Charts™](https://www.tradingview.com/) v4.2.1. Copyright (с) 2024 TradingView, Inc. См. THIRD_PARTY_NOTICES.txt.
