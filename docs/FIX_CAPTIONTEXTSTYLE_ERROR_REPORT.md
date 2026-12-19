# Диагностика и исправление ошибки запуска FreeTeachClass Beta

## Описание ошибки

Во время загрузки `MainWindow.xaml` 발생alo исключение:
- `Microsoft.UI.Xaml.Markup.XamlParseException`
- `Cannot find a Resource with the Name/Key CaptionTextStyle`
- HResult: `802b000a`

## Причина

В `MainWindow.xaml` (строка 30) разметка ссылалась на статический ресурс `CaptionTextStyle`:
```xml
Style="{StaticResource CaptionTextStyle}"
```

Ресурс с таким ключом не был объявлен ни в `MainWindow.xaml`, ни в словаре ресурсов приложения. Единственное близкое определение — стиль `SpruceCaptionTextStyle` в `Styles/Spruce/Typography.xaml` (строка 51). Имена ключей не совпадали, поэтому ресурс не находился при загрузке окна.

## Внесённое изменение

| Файл | Строка | Было | Стало |
|------|--------|------|-------|
| `src/FreeTeachClass.App/MainWindow.xaml` | 30 | `Style="{StaticResource CaptionTextStyle}"` | `Style="{StaticResource SpruceCaptionTextStyle}"` |

Только одна замена ссылки. Словари ресурсов (`Typography.xaml` и др.) не изменялись.

## Проверка отсутствия других ссылок

Поиск `StaticResource CaptionTextStyle` по всем исходным XAML-файлам `src/FreeTeachClass.App` — **нет совпадений**. Осталось только определение `SpruceCaptionTextStyle` в `Typography.xaml` (строка 51), которое является корректным и теперь используется.

## Результат Release x64 сборки

```
dotnet build src/FreeTeachClass.App/FreeTeachClass.App.csproj -c Release -p:Platform=x64 --no-incremental --nologo
```
- **Build succeeded.**
- **0 Error(s)**
- 51 предупреждений WMC1506 (информационные, про OneWay bindings — не ошибки, не исправлялись)

## Результаты тестов

| Набор тестов | Команда | Результат |
|--------------|---------|-----------|
| Application | `dotnet test tests/FreeTeachClass.Application.Tests/... -c Release` | **171 passed, 0 failed** |
| Infrastructure | `dotnet test tests/FreeTeachClass.Infrastructure.Tests/... -c Release` | **54 passed, 0 failed** |

Оба набора прошли без падений. Количество пройденных тестов совпадает с базой Phase 1 (171 + 54 = 225).

## Что проверялось, а что нет

**Проверено (выполнено):**
1. Исправление ссылки в `MainWindow.xaml:30`.
2. Поиск всех ссылок на отсутствующий `CaptionTextStyle` в исходниках — не найдено.
3. Release x64 сборка — 0 ошибок.
4. Application тесты — 171 passed / 0 failed.
5. Infrastructure тесты — 54 passed / 0 failed.

**Не проверяемо в рамках этой задачи:**
- Фактический запуск приложения (WinUI runtime) — не выполнялось. Сборка и тесты подтверждают структурную корректность, но не гарантируют отсутствие runtime-проблем при отображении окна.

## Ограничения соблюдены

- Не переписывался `MainWindow.xaml` целиком (только одна замена строки).
- Дизайн Spruce, архитектура, DI, навигация, OAuth — не изменены.
- Alpha не затрагивалась.
- Зависимости не добавлялись.
- Посторонние предупреждения/ошибки не исправлялись.
- Рефакторинг не выполнялся.
- Все текущие изменения проекта сохранены.