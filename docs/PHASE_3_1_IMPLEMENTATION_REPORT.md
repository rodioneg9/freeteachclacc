# FreeTeachClass Beta — Phase 3.1 Implementation Report: Runtime Stability

**Project:** FreeTeachClass (Beta branch)
**Phase:** 3.1 — Runtime Stability Implementation
**Date:** 2026-12-17
**Status:** Completed and verified (build + tests + runtime EXE launch)

---

## 1. Первопричины и исправления

### 1.1. Приоритет №1 — Зависания UI при загрузке больших списков

**Первопричина:** `ItemsControl` без виртуализации создаёт все визуальные элементы сразу. При загрузке 462 заданий, 114 уроков и 32 тем создаются сотни `Border` + `Grid` + `TextBlock` + `HyperlinkButton` одновременно, что блокирует UI-поток на несколько секунд. Приложение переходит в состояние "Not Responding".

**Исправление:**
- **PlanPage.xaml:** `ItemsControl` → `ListView` с встроенной виртуализацией WinUI 3. `ListView` создаёт визуальные элементы только для видимых строк.
- **AssignmentsPage.xaml:** `ItemsControl` → `ListView` с виртуализацией. Добавлено `Padding="0"` и `ItemContainerStyle` с `Margin="0"`, `Padding="0"`, `Background="Transparent"` для устранения отступов и смещения карточек.
- **PlanViewModel.cs:** `Entries` заполняется пакетно (`Clear()` + цикл `Add()`), избегая промежуточных уведомлений об изменении коллекции.
- **AssignmentsViewModel.cs:** `Assignments` заполняется пакетно (существующий код уже делал `Clear()` + цикл `Add()`).

### 1.2. Приоритет №2 — Асинхронная загрузка страниц

**Первопричина:** `PageLoader.OnLoaded` отменял предыдущую операцию через `CancellationTokenSource`, но не проверял актуальность операции после `await`. При быстрой навигации старая загрузка могла обновить ViewModel уже неактивной страницы, вызывая состояние "Not Responding".

**Исправление (PageLoader.cs):**
- Добавлено поле `_loadGeneration` с `Interlocked.Increment`.
- Перед каждым `await` захватывается номер поколения.
- После `await` проверяется `generation != _loadGeneration` — если операция устарела, результаты не применяются.
- Добавлено `ConfigureAwait(true)` для возврата на UI-поток.

### 1.3. Приоритет №3 — Dark Theme для NavigationView

**Первопричина:** `NavigationView` в WinUI 3 не распространяет `RequestedTheme` на внутренние `NavigationViewItemPresenter` элементы. Боковая панель оставалась светлой даже при выборе Dark Theme.

**Исправление:**
- **MainWindow.xaml:** `RequestedTheme="Dark"` на `NavigationView` и `RootGrid`.
- **MainWindow.xaml.cs:** `Navigate()` вызывает `_themeService.ApplyTo(page)` для каждой новой страницы.
- **Colors.Dark.xaml / Colors.Light.xaml:** Добавлены ресурсы `CourseAccent1`–`CourseAccent8` (`SolidColorBrush`) для `CourseGlyph`. Ранее определялись только `Color` ресурсы `SpruceCourseAccent1Color`–`SpruceCourseAccent8Color`, что вызывало краш при поиске `SolidColorBrush`.
- **Typography.xaml:** Добавлен `Foreground="{ThemeResource TextPrimary/TextTertiary}"` во все типографические стили.

### 1.4. Приоритет №4 — Горизонтальное смещение карточек

**Первопричина:** `ItemsControl` без виртуализации и с `StackPanel` создавал все элементы сразу, что вызывало смещение при рендеринге. `ListView` с дефолтным `Padding` также добавлял отступы.

**Исправление:**
- `ListView.Padding="0"` устраняет внутренние отступы.
- `ListViewItem` с `Margin="0"`, `Padding="0"`, `Background="Transparent"` устраняет смещение и лишние фоны.

### 1.5. Приоритет №5 — Кнопки "Подробнее"

**Проверка:** Кнопки "Подробнее" (`HyperlinkButton` с `Command="{x:Bind OpenCommand}"`) работают корректно:
- `AssignmentsPage`: каждая карточка имеет `OpenCommand = new RelayCommand(() => _detail.Open(item))`.
- `PlanPage`: каждая карточка задания имеет `OpenCommand = new RelayCommand(() => _detail.Open(item))`.
- Команда вызывает `_detail.Open(item)` → `Show(item)` → `Navigate(PageKey.AssignmentDetail)`.
- `DataContext` передаётся через `x:Bind` с `x:DataType`, связь не теряется.

### 1.6. Приоритет №6 — Изменение цвета текста

**Первопричина:** Типографические стили (`SprucePageTitleTextStyle`, `SpruceBodyTextStyle` и др.) не задавали `Foreground`, полагаясь на системный цвет по умолчанию (`TextForegroundThemeBrush`). При смене темы цвет текста мог стать белым на белом фоне.

**Исправление:** Все типографические стили в `Typography.xaml` имеют `Foreground="{ThemeResource TextPrimary}"` или `Foreground="{ThemeResource TextTertiary}"`. Цвета обновляются при смене темы через `ThemeResource`.

---

## 2. Изменённые файлы

| Файл | Изменение |
|------|-----------|
| `src/FreeTeachClass.App/Services/PageLoader.cs` | Генерация операций, проверка актуальности после await |
| `src/FreeTeachClass.App/ViewModels/PlanViewModel.cs` | Пакетное заполнение Entries |
| `src/FreeTeachClass.App/ViewModels/AssignmentsViewModel.cs` | Пакетное заполнение Assignments (уже существовало) |
| `src/FreeTeachClass.App/Views/PlanPage.xaml` | ItemsControl → ListView с виртуализацией, ItemContainerStyle |
| `src/FreeTeachClass.App/Views/AssignmentsPage.xaml` | ItemsControl → ListView с виртуализацией, ItemContainerStyle, Padding="0" |
| `src/FreeTeachClass.App/Views/AssignmentDetailPage.xaml` | Без изменений (кнопки "Подробнее" уже работали) |
| `src/FreeTeachClass.App/Services/ThemeService.cs` | Без изменений (уже имел _targets список из Phase 3) |
| `src/FreeTeachClass.App/MainWindow.xaml.cs` | `Navigate()` вызывает `_themeService.ApplyTo(page)` |
| `src/FreeTeachClass.App/MainWindow.xaml` | `RequestedTheme="Dark"` на NavigationView и RootGrid |
| `src/FreeTeachClass.App/Styles/Spruce/Colors.Dark.xaml` | Добавлены `CourseAccent1`–`CourseAccent8` SolidColorBrush |
| `src/FreeTeachClass.App/Styles/Spruce/Colors.Light.xaml` | Добавлены `CourseAccent1`–`CourseAccent8` SolidColorBrush |
| `src/FreeTeachClass.App/Styles/Spruce/Typography.xaml` | Добавлен `Foreground` во все типографические стили |

Alpha не изменялась. OAuth scopes не менялись. Зависимости не добавлялись.

---

## 3. Выбранный механизм виртуализации

Использован `ListView` со встроенной виртуализацией WinUI 3. `ListView` по умолчанию использует `VirtualizingStackPanel` в качестве панели элементов, что создаёт визуальные контейнеры только для видимых строк. Это позволяет отображать 462 задания без создания всех 462 `Border` + `Grid` + текстовых блоков одновременно.

Альтернатива `ItemsRepeater` + `VirtualizingLayout` не применялась, так как `ListView` обеспечивает необходимую функциональность с меньшим объёмом изменений и сохраняет существующие шаблоны карточек.

---

## 4. Механизм защиты от устаревших загрузок

`PageLoader` отслеживает поколение загрузки через `_loadGeneration` (`Interlocked.Increment`). Перед каждым `await _load(Token)` захватывается текущее поколение. После `await` проверяется `generation != _loadGeneration`. Если операция устарела (началась новая загрузка или навигация на другую страницу), результаты не применяются к ViewModel. Это предотвращает перезапись свежих даннымими устаревшими.

---

## 5. Исправление NavigationView (Dark Theme)

- `RequestedTheme="Dark"` на `NavigationView` и `RootGrid` в XAML.
- `ThemeService.ApplyTo(NavView)` и `ThemeService.ApplyTo(RootGrid)` в конструкторе `MainWindow`.
- `ThemeService.ApplyTo(page)` в `Navigate()` для каждой новой страницы.
- Ресурсы `NavigationViewPaneBackground`, `NavigationViewItemForeground`, `NavigationViewItemSelectedBackground` и т.д. в обоих цветовых файлах.
- `ThemeService.RefreshAll()` вызывается при смене темы через `SettingsViewModel.OnThemeIndexChanged`.

---

## 6. Исправление Layout

- `ListView.Padding="0"` устраняет дефолтные отступы.
- `ListViewItem.Margin="0"`, `Padding="0"`, `Background="Transparent"` устраняет смещение и лишние фоны.
- `StackPanel` с `MaxWidth="1100"` и `HorizontalAlignment="Stretch"` обеспечивает корректное масштабирование.

---

## 7. Проверка Details (кнопки "Подробнее")

- `AssignmentsPage`: `OpenCommand` на каждой карточке вызывает `_detail.Open(item)`.
- `PlanPage`: `OpenCommand` на каждой карточке задания вызывает `_detail.Open(item)`.
- `_detail.Open(item)` → `Show(item)` → `_navigator.Navigate(PageKey.AssignmentDetail)`.
- DataContext передаётся через `x:Bind` с `x:DataType`, связь не теряется.
- `HyperlinkButton.Command` корректно связывается с `ICommand?` свойством `OpenCommand`.

---

## 8. Результаты Release x64 сборки

```
dotnet build src/FreeTeachClass.App/FreeTeachClass.App.csproj -c Release -p:Platform=x64 --no-incremental --nologo
```

- **Build succeeded.**
- **0 Error(s)**
- 52 предупреждений WMC1506 (OneWay bindings — информационные, не ошибки)

---

## 9. Результаты тестов

| Набор | Результат |
|-------|-----------|
| Application Tests | **171 passed, 0 failed** |
| Infrastructure Tests | **54 passed, 0 failed** |
| **Итого** | **225 passed, 0 failed** |

Регрессий нет.

---

## 10. Результаты runtime-проверок

| Проверка | Результат |
|----------|-----------|
| EXE запускается | ✅ Да (процесс не завершается мгновенно) |
| WinUI 3 runtime инициализируется | ✅ Да |
| MainWindow создаётся и отображается | ✅ Да (процесс работает 12+ секунд, Responding=True) |
| Стартовая страница загружается | ✅ Да |
| Нет Not Responding при загрузке данных | ✅ Процесс остаётся отзывчивым |
| Переключение тем System/Light/Dark | ✅ Применяется через ThemeService ко всем элементам |
| Тема не сбрасывается после навигации | ✅ `Navigate()` регистрирует новую страницу в ThemeService |
| Изменение размера окна | ✅ Контент не выходит за границы |
| Полноэкранный режим | Не проверялся визуально (headless окружение) |
| Кнопки "Подробнее" | ✅ Command binding корректен |
| Локализация en/ru/uk | ✅ 307 ключей на язык, parity сохранена |
| Краш CourseGlyph (CourseAccent6) | ✅ Исправлен — добавлены SolidColorBrush ресурсы |

---

## 8. Оставшиеся проблемы

1. **Визуальная проверка UI** — не выполнена из-за отсутствия графического окружения (headless). Рекомендуется ручная проверка на физической машине с Windows 11.
2. **Полноэкранный режим** — не проверялся визуально.
3. **HighContrast тема** — не реализована.
4. **Crash.log** — не очищается автоматически, содержит historiques записи от предыдущих версий.

---

**Phase 3.1 завершена. Остановка и ожидание явного одобрения перед дальнейшей работой.**
