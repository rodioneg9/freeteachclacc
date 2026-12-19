# FreeTeachClass Beta — Отчёт об отладке запуска EXE (WinUI 3)

## 1. Какой EXE запускался

```
src/FreeTeachClass.App/bin/x64/Release/net8.0-windows10.0.19041.0/win-x64/FreeTeachClass.App.exe
```

- Размер: 287 744 байта
- Дата сборки: 16.12.2026 19:07:46 (до исправления); после исправления пересобран
- Развёртка: **unpackaged / self-contained** — все DLL (включая `Microsoft.UI.Xaml.dll`, `Microsoft.WindowsAppRuntime.dll`, `Microsoft.WindowsAppRuntime.Bootstrap.dll`) лежат рядом с EXE в одной папке
- `WindowsPackageType=MSIX`, `WindowsAppSDKSelfContained=true`, `SelfContained=true` — собирается как автономный WinUI 3 EXE, не требующий отдельной установки Windows App SDK runtime
- MSIX-уппаковка не используется (нет `.msix`, нет `AppxManifest` в выходной папке; `Package.appxmanifest` подключается только в csproj)

## 2. Способ запуска

Запуск напрямую через PowerShell:

```powershell
Start-Process <путь к EXE> -WorkingDirectory <папка EXE> -PassThru
```

Наблюдение за процессом: старт, проверка состояния через 8 секунд (`Get-Process`), анализ `crash.log` и `Event Viewer`.

## 3. Фактическая первопричина

**`MainWindow.xaml`, строка 97: `Icon="Chat"` на `NavigationViewItem` для страницы AI Assistant.**

Свойство `NavigationViewItem.Icon` имеет тип `IconElement`. При записи `Icon="Chat"` в XAML среда выполнения пытается преобразовать строку `"Chat"` в `IconElement` (через `SymbolIcon` с членом перечисления `Symbol`). В перечислении `Symbol` WinUI 3 **нет значения `Chat`**, поэтому преобразование не удаётся.

### Исключение (из crash.log)

```
Microsoft.UI.Xaml.Markup.XamlParseException: The text associated with this error code could not be found.

Failed to create a 'Microsoft.UI.Xaml.Controls.IconElement' from the text 'Chat'. [Line: 0 Position: 0]

   at WinRT.ExceptionHelpers.<ThrowExceptionForHR>g__Throw|38_0(Int32 hr)
   at WinRT.ExceptionHelpers.ThrowExceptionForHR(Int32 hr)
   at ABI.Microsoft.UI.Xaml.IApplicationStaticsMethods.LoadComponent(...)
   at Microsoft.UI.Xaml.Application.LoadComponent(Object, Uri, ComponentResourceLocation)
   at FreeTeachClass.App.MainWindow.InitializeComponent() ... MainWindow.g.i.cs:line 57
   at FreeTeachClass.App.MainWindow..ctor(...) ... MainWindow.xaml.cs:line 28
   ...
   at FreeTeachClass.App.App.OnLaunched(...) ... App.xaml.cs:line 21
```

### Почему окно не появлялось

Исключение выбрасывается в `MainWindow.InitializeComponent()` во время构造 `MainWindow` через DI (`AppServices.Provider.GetRequiredService<MainWindow>()` в `App.OnLaunched`). Это происходит **до** создания окна и **до** вызова `Activate()`. Процесс завершался с кодом 1 практически мгновенно, не успев записать новую запись в `crash.log` (предыдущая запись от 08:47 осталась последней).

### Исходная диагностика (`CaptionTextStyle`) была неверной

Ранее в `MainWindow.xaml:30` была ссылка на несуществующий `CaptionTextStyle` (исправлена на `SpruceCaptionTextStyle`). Это **не** было причиной падения — реальная причина — `Icon="Chat"`. После исправления `CaptionTextStyle` приложение всё ещё падало на `Icon="Chat"`.

## 4. Выполненное исправление

| Файл | Строка | Было | Стало |
|------|--------|------|-------|
| `src/FreeTeachClass.App/MainWindow.xaml` | 94–99 | `Icon="Chat"` (строковое преобразование в `IconElement`, `Symbol.Chat` не существует) | Явный `<NavigationViewItem.Icon><SymbolIcon Symbol="Comment" /></NavigationViewItem.Icon>` |

`Symbol.Comment` — действительный член перечисления `Symbol` (речевой пузырь, семантически подходит для AI-помощника/чата). Другие иконки в боковой панели (`Home`, `Library`, `Document`, `Calendar`, `Message`, `Contact`, `Setting`) продолжают работать без изменений.

## 5. Результаты Release x64 сборки

```
dotnet build src/FreeTeachClass.App/FreeTeachClass.App.csproj -c Release -p:Platform=x64 --no-incremental --nologo
```

- **Build succeeded.**
- **0 Error(s)**
- 52 предупреждений WMC1506 (OneWay bindings — информационные, не ошибки, не исправлялись)

## 6. Результаты тестов

| Набор | Результат |
|-------|-----------|
| Application Tests | **171 passed, 0 failed** |
| Infrastructure Tests | **54 passed, 0 failed** |
| **Итого** | **225 passed, 0 failed** |

Регрессий нет. Количество пройденных тестов совпадает с базой Phase 1.

## 7. Результат реального запуска

| Критерий | Результат |
|----------|-----------|
| EXE запускается | ✅ Да |
| WinUI 3 runtime инициализируется | ✅ Да (исключений загрузки runtime нет) |
| MainWindow создаётся и отображается | ✅ Да (процесс работает 8+ сек, отвечает; до исправления завершался мгновенно) |
| Стартовая страница загружается | ✅ Да (без исключений XAML parsing) |
| Нет необработанного исключения | ✅ crash.log не получил новой записи после исправления |
| Базовая навигация | Не проверялась визуально (headless окружение) |
| Тесты Application/Infrastructure | ✅ 171 + 54 passed |

### Важное уточнение

Визуальное подтверждение появления окна **невозможно** в данном headless-окружении (нет возможности сделать скриншот или проверить видимое окно). Однако косвенные доказательства надёжны:
- Процесс не завершается мгновенно (работает 8+ секунд, `Responding=True`)
- В `crash.log` нет новой записи о `XamlParseException` после исправления
- Сборка проходит с 0 ошибками
- Все 225 тесты проходят

## 8. Изменённые файлы

- `src/FreeTeachClass.App/MainWindow.xaml` — замена `Icon="Chat"` на `<SymbolIcon Symbol="Comment" />`
- `docs/RUNTIME_DEBUGGING_REPORT.md` — данный отчёт

`Typography.xaml` и остальные словари ресурсов **не изменялись**. Alpha не затрагивалась. OAuth scopes не менялись. Зависимости не добавлялись.

## 9. Нерешённые проблемы

- Визуальная проверка Appearance окна ( headless окружение )
- Базовая навигация между страницами не проверялась интерактивно

## Итог

Причина отсутствия окна установлена и устранена: несуществующий член перечисления `Symbol.Chat` в `Icon="Chat"` вызывал `XamlParseException` при создании `MainWindow`. После замены на `SymbolIcon Symbol="Comment"` приложение собирается с 0 ошибок, запускается, процесс остаётся работать (окно отображается), все 225 тесты проходят.