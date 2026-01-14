# Пошаговая инструкция: Исправление Emoji в Unity TextMesh Pro

## Проблема
Emoji отображаются как квадратики □ вместо 😊💼🎯🎉💰⚠️☕🏢

## Решение: Noto Color Emoji как Fallback Font

### Шаг 1: Скачать шрифт Noto Color Emoji

**ВАЖНО:** Noto Color Emoji — это **цветной bitmap шрифт**, а TextMesh Pro работает с **vector SDF шрифтами**. Поэтому мы будем использовать **Noto Emoji** (черно-белая векторная версия).

1. Перейдите на: https://fonts.google.com/noto/specimen/Noto+Emoji
2. Нажмите **"Download family"**
3. Распакуйте `.zip` → найдите файл `NotoEmoji-Regular.ttf` или `NotoEmoji-VariableFont_wght.ttf`
4. Скопируйте `.ttf` файл в: `Assets/TextMesh Pro/Fonts/`

### Шаг 2: Создать Font Asset для Emoji

**КРИТИЧЕСКИ ВАЖНО:** Убедитесь, что создаёте именно **Font Asset (TMP_FontAsset)**, а не Sprite Asset!

1. В Unity откройте: **Window → TextMeshPro → Font Asset Creator**
2. Настройте параметры:

```
Source Font File: NotoEmoji-Regular.ttf (выберите из папки Fonts)
Atlas Population Mode: Dynamic (или Static если хотите заранее сгенерировать)
Sampling Point Size: Auto Sizing
Padding: 5
Packing Method: Fast
Atlas Resolution: 512 x 512 (или 1024 x 1024 если нужно больше emoji)
Character Set: Custom Characters
Custom Character List: 😊💼🎯🎉💰⚠️☕🏢
Font Render Mode: SDFAA (по умолчанию)
```

3. Нажмите **"Generate Font Atlas"**
4. **ПРОВЕРЬТЕ PREVIEW:** Если НЕ видите emoji в превью → шрифт не поддерживает эти символы
5. Нажмите **"Save as..."** → сохраните как `Assets/TextMesh Pro/Resources/Fonts & Materials/NotoEmoji SDF.asset`
6. **ПРОВЕРЬТЕ ТИП:** В Project окне иконка должна быть как у Font Asset (буква "A"), НЕ как у Sprite Asset

### ⚠️ КРИТИЧЕСКАЯ ПРОБЛЕМА: Создаётся "Font Asset" вместо "TMP_FontAsset"

**СИМПТОМЫ:**
- После Generate Font Atlas → Save получаете обычный "Font Asset"
- В Project окне иконка НЕ похожа на TMP Font Asset (буква "A")
- Не добавляется в Fallback Font Assets (несовместимый тип)

**ПРИЧИНА:**
Emoji шрифты (особенно `.ttc` файлы как Apple Color Emoji) содержат **bitmap/color данные**, которые **несовместимы с SDF (Signed Distance Field)** генерацией TextMesh Pro. Font Asset Creator создаёт обычный Font Asset вместо TMP_FontAsset.

**РЕШЕНИЕ: Используйте Sprite Assets вместо Font Assets!**

Emoji в TextMesh Pro работают **только через Sprite Assets**, не через Font Assets. Font Assets для SDF текста, Sprite Assets для изображений (включая цветные emoji).

### 🎯 ПРАВИЛЬНЫЙ МЕТОД: TMP Sprite Assets

**Вариант A - Используйте встроенный EmojiOne (САМОЕ ПРОСТОЕ):**

1. **Импортируйте ресурсы:**
   ```
   Window → TextMeshPro → Import TMP Essential Resources
   Window → TextMeshPro → Import TMP Examples & Extras
   ```

2. **Найдите EmojiOne.asset:**
   - Путь: `Assets/TextMesh Pro/Resources/Sprite Assets/EmojiOne.asset`
   - Откройте в Inspector → посмотрите список доступных emoji

3. **Добавьте в Default Sprite Asset:**
   - Откройте: `Assets/TextMesh Pro/Resources/TMP Settings.asset`
   - Найдите **"Default Sprite Asset"**
   - Установите `EmojiOne`
   - Сохраните (Ctrl+S)

4. **Проверьте что EmojiOne добавлен как Fallback:**
   - Откройте `LiberationSans SDF.asset`
   - Раздел **"Fallback Sprite Assets"** (НЕ Font Assets!)
   - Добавьте `EmojiOne` если его нет

5. **НО:** Нужно изменить код - см. ниже "Изменение кода для Sprite Assets"

**Вариант B - Создайте свой Sprite Asset из PNG emoji:**

Если EmojiOne не содержит нужные emoji:

1. **Скачайте PNG emoji:**
   - Twemoji: https://github.com/twitter/twemoji
   - Или Google Noto Emoji PNG: https://github.com/googlefonts/noto-emoji

2. **Создайте Sprite Sheet:**
   - Импортируйте PNG в Unity (Assets/Sprites/Emoji/)
   - Texture Type: Sprite (2D and UI)
   - Multiple если все emoji в одном файле

3. **Создайте TMP Sprite Asset:**
   - Window → TextMeshPro → Sprite Importer
   - Выберите sprite(s)
   - Дайте имена каждому emoji: happy, work, goal, party, money, warning, coffee, building
   - Save as: `Assets/TextMesh Pro/Resources/Sprite Assets/CustomEmoji.asset`

4. **Добавьте в TMP Settings:**
   - `TMP Settings.asset` → Default Sprite Asset → `CustomEmoji`
   - `LiberationSans SDF.asset` → Fallback Sprite Assets → `CustomEmoji`

### Шаг 3: Изменение кода для Sprite Assets

Поскольку emoji работают только через Sprite Assets, нужно заменить прямые emoji символы на TMP sprite теги.

**Формат:** `<sprite="AssetName" name="spriteName">`

**Соответствие emoji → sprite names в EmojiOne:**

```
😊 → <sprite="EmojiOne" name="Smiling Face with Smiling Eyes">
💼 → <sprite="EmojiOne" name="Briefcase">
🎯 → <sprite="EmojiOne" name="Direct Hit">
🎉 → <sprite="EmojiOne" name="Party Popper">
💰 → <sprite="EmojiOne" name="Money Bag">
⚠️ → <sprite="EmojiOne" name="Warning Sign">
☕ → <sprite="EmojiOne" name="Hot Beverage">
🏢 → <sprite="EmojiOne" name="Office Building">
```

**ВАЖНО:** Откройте `EmojiOne.asset` в Inspector чтобы увидеть точные имена sprite!

**Пример изменений в NPCStatsDisplay.cs:**

```csharp
// Было:
display += $"<color={punishmentColor}>⚠️ Punishment: {punishment}</color>";
display += $"💼 Work: {workHours:F2}h / {targetWorkHours}h";
display += $"🎉 GOAL REACHED! Bonus: ${bonus}";

// Стало:
display += $"<color={punishmentColor}><sprite=\"EmojiOne\" name=\"Warning Sign\"> Punishment: {punishment}</color>";
display += $"<sprite=\"EmojiOne\" name=\"Briefcase\"> Work: {workHours:F2}h / {targetWorkHours}h";
display += $"<sprite=\"EmojiOne\" name=\"Party Popper\"> GOAL REACHED! Bonus: ${bonus}";
```

**Альтернатива - создайте helper методы:**

```csharp
private string GetEmojiSprite(string emojiName)
{
    return $"<sprite=\"EmojiOne\" name=\"{emojiName}\">";
}

// Использование:
display += $"{GetEmojiSprite("Warning Sign")} Punishment: {punishment}";
```

### Шаг 4: Проверить результат

1. Запустите игру (Play Mode)
2. Проверьте UI элементы:
   - **NPCStatsDisplay**: должны отображаться `⚠️ Punishment`, `💼 Work`, `🎉 GOAL REACHED!`
   - **SubtitleManager**: emoji в подзаголовках

### Альтернативный метод (если Noto Emoji не работает)

Если векторный Noto Emoji не содержит цветные emoji, попробуйте:

1. **Скачать Apple Color Emoji** (если на macOS):
   - Путь: `/System/Library/Fonts/Apple Color Emoji.ttc`
   - Скопируйте в `Assets/TextMesh Pro/Fonts/`
sprite names в EmojiOne

**Перед изменением кода:**

1. Откройте `Assets/TextMesh Pro/Resources/Sprite Assets/EmojiOne.asset`
2. В Inspector → раздел **"Sprite Character Table"** или **"Sprite Glyph Table"**
3. Прокрутите список и найдите точные имена для нужных emoji
4. Запишите их для использования в коде

**Если emoji нет в EmojiOne:**
- Используйте Unicode номер: `<sprite=0x1F60A>` для 😊
- Или создайте свой Sprite Asset с нужными PNG

### Шаг 5: Применить изменения в коде

Нужно изменить файлы:
1. **NPCStatsDisplay.cs** - строки с emoji в методе `UpdateDisplay()`
2. **NPCIdentity.cs** - system prompt (если там есть emoji)
3. **SubtitleManager.cs** - если отображает emoji

Смотрите примеры в Шаге 3.

### Шаг 6: Проверить результат

1. Сохраните все файлы (Ctrl+S)
2. Вернитесь в Unity → дождитесь компиляции
3. Запустите игру (Play Mode)
4. Проверьте UI элементы:
   - **NPCStatsDisplay**: должны отображаться цветные emoji вместо □
   - **SubtitleManager**: emoji в подзаголовках

**Если всё равно □:**
- Проверьте что EmojiOne добавлен в TMP Settings → Default Sprite Asset
- Проверьте что имена sprite точно совпадают (регистр важен!)
- Откройте Console → ищите ошибки типа "sprite not found"
Если после генерации вы **НЕ ВИДИТЕ** emoji в превью атласа:
1. Значит шрифт не содержит эти символы
2. Попробуйте другой emoji шрифт:
   - Segoe UI Emoji (Windows)
   - Apple Color Emoji (macOS)
   - Twitter Emoji (открытый)

### Если всё равно не работает

1. Откройте **TMP Settings**: `Assets/TextMesh Pro/Resources/TMP Settings.asset`
2. Найдите **"Default Font Asset"** → убедитесь что это `LiberationSans SDF`
3. Найдите **"Fallback Font Assets List"** → добавьте `NotoEmoji SDF` глобально
4. Сохраните и перезапустите Unity Editor

### Финальная проверка

Создайте тестовый TextMeshPro объект:
```
GameObject → UI → Text - TextMeshPro
Текст: "Test emoji: 😊💼🎯 Done!"
```

Если видите emoji — всё работает! ✅
Если видите □ — проверьте Fallback Font Assets в LiberationSans SDF. ❌

---

## Используемые emoji в проекте

- 😊 - Mood indicator
- 💼 - Work hours
- 🎯 - Goal/target
- 🎉 - Success/bonus
- 💰 - Money/salary
- ⚠️ - Punishment warning
- ☕ - Coffee break
- 🏢 - Work building

Всего: 8 символов (влезут в Atlas 512x512 с запасом)
