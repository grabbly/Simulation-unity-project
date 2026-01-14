# Настройка субтитров для AI Reasoning

## Быстрая настройка в Unity Editor:

### 1. Создайте Canvas для UI:
1. В иерархии: `Right Click → UI → Canvas`
2. Назовите его "SubtitlesCanvas"
3. В компоненте Canvas установите:
   - Render Mode: Screen Space - Overlay
   - Canvas Scaler: Scale With Screen Size (рекомендуется)

### 2. Создайте Text элемент:
1. `Right Click на SubtitlesCanvas → UI → Text`
2. Назовите его "SubtitleText"
3. Настройте Rect Transform:
   - Anchor: Bottom Center (или где хотите видеть субтитры)
   - Pos X: 0, Pos Y: 100 (от низа экрана)
   - Width: 1400, Height: 200
   
4. Настройте Text компонент:
   - Font Size: 28-32
   - Alignment: Center/Middle
   - Color: White
   - Best Fit: включить (опционально)
   - Horizontal Overflow: Wrap
   - Vertical Overflow: Overflow

5. Добавьте Outline эффект (опционально):
   - `Add Component → UI → Outline`
   - Effect Distance: (2, -2)
   - Color: Black

6. Добавьте CanvasGroup для плавного fade:
   - `Add Component → Canvas Group`

### 3. Добавьте SubtitleManager:
1. Создайте пустой GameObject: `Right Click → Create Empty`
2. Назовите его "SubtitleManager"
3. `Add Component → SubtitleManager`
4. В инспекторе:
   - Subtitle Text: перетащите ваш "SubtitleText" объект
   - Display Duration: 5 (секунд, по умолчанию)
   - Fade Out Duration: 0.5

### 4. Готово!
Теперь при каждом принятии решения AI, его reasoning будет отображаться как субтитры внизу экрана.

## Альтернативная настройка с TextMeshPro (рекомендуется):

Если хотите лучшее качество текста:

1. Замените UI → Text на `UI → TextMeshPro - Text`
2. В SubtitleManager.cs замените:
   ```csharp
   using UnityEngine.UI; // убрать
   using TMPro; // добавить
   
   public Text subtitleText; // заменить на:
   public TextMeshProUGUI subtitleText;
   ```

## Дополнительные настройки:

### Стилизация:
- Добавьте Shadow или Outline для лучшей читаемости
- Используйте шрифт с хорошей кириллицей
- Цвет фона панели для контраста (Panel под Text)

### Позиционирование:
- Нижние субтитры: Anchor Bottom, Y = 100
- Верхние субтитры: Anchor Top, Y = -100
- По центру: Anchor Middle Center

### Анимация:
- CanvasGroup уже добавлен для fade эффекта
- Можно добавить Animator для дополнительных эффектов
