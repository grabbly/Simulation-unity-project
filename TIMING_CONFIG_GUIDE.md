# TimingConfig - Централизованное управление временными интервалами

## Описание

**TimingConfig** — это ScriptableObject для управления всеми таймингами, паузами и интервалами в симуляции из одного места.

## Создание файла конфигурации

1. В Unity: `Assets/Resources/` (создайте папку если её нет)
2. Правый клик → `Create → Simulation → Timing Config`
3. Назовите файл `TimingConfig` (ВАЖНО: это имя используется для автозагрузки)

## Параметры конфигурации

### AI Decision Timing (Принятие решений ИИ)

- **delayBeforeActionExecution** (1.0s) - пауза ПОСЛЕ показа мыслей, ПЕРЕД выполнением действия
  - Позволяет пользователю прочитать reasoning перед тем как NPC начнёт действовать
  
- **delayBeforeNextDecision** (2.0s) - пауза ПОСЛЕ выполнения действия, ПЕРЕД следующим запросом к ИИ
  - Даёт время на завершение анимаций и визуальную обратную связь
  
- **aiDecisionInterval** (5.0s) - интервал между автоматическими запросами решений (если включен цикл)

### Subtitle Timing (Субтитры)

- **subtitleDisplayDuration** (5.0s) - как долго субтитры остаются на экране
- **subtitleFadeOutDuration** (0.5s) - длительность плавного исчезновения

### Animation Timing (Анимации)

- **rotationDuration** (0.3s) - длительность плавного поворота через DOTween
- **cameraFollowDuration** (0.5s) - длительность плавного следования камеры

### System Timing (Системные интервалы)

- **punishmentCheckInterval** (10.0s) - интервал проверки наказания за безделье
- **statsDisplayUpdateInterval** (0.5s) - интервал обновления UI со статистикой NPC
- **httpRequestTimeout** (20s) - таймаут HTTP запросов к AI API
- **uiUpdateThrottle** (0.1s) - минимальное время между обновлениями UI

## Как это работает

### Новый порядок выполнения в AIDecisionController:

```
1. Запрос к AI → получение ответа
2. ✨ Показать субтитры с мыслями (💭 reasoning)
3. ⏸️ Пауза delayBeforeActionExecution (1.0s)
4. 🎬 Выполнить действие (move_to, look_around, etc.)
5. ⏸️ Пауза delayBeforeNextDecision (2.0s)
6. 🔄 Готов к следующему запросу
```

### Преимущества:

- **Читаемость**: пользователь видит что NPC думает ПЕРЕД действием
- **Визуальная связность**: пауза между мыслью и действием создаёт причинно-следственную связь
- **Контроль темпа**: все паузы настраиваются в одном месте
- **Отладка**: легко ускорить/замедлить симуляцию меняя один файл

## Использование в коде

Все компоненты автоматически загружают TimingConfig:

```csharp
// AIDecisionController.cs
public TimingConfig timingConfig; // Авто-загрузка если null

// В коде:
float delay = timingConfig.delayBeforeActionExecution;
yield return new WaitForSeconds(delay);
```

Если TimingConfig не назначен в Inspector, загружается автоматически из `Resources/TimingConfig.asset`.

## Компоненты использующие TimingConfig

- ✅ **AIDecisionController** - паузы между мыслями/действиями/решениями
- ✅ **SubtitleManager** - длительность показа и fade out
- ✅ **WorldController** - длительность поворотов
- ✅ **NPCAgent** - интервал проверки наказания
- ✅ **NPCStatsDisplay** - интервал обновления UI

## Рекомендуемые настройки

### Медленный темп (для демонстрации):
```
delayBeforeActionExecution = 2.0s
delayBeforeNextDecision = 3.0s
subtitleDisplayDuration = 7.0s
rotationDuration = 0.5s
```

### Быстрый темп (для тестирования):
```
delayBeforeActionExecution = 0.3s
delayBeforeNextDecision = 0.5s
subtitleDisplayDuration = 2.0s
rotationDuration = 0.2s
```

### По умолчанию (сбалансировано):
```
delayBeforeActionExecution = 1.0s
delayBeforeNextDecision = 2.0s
subtitleDisplayDuration = 5.0s
rotationDuration = 0.3s
```

## Пример сценария

```
[00:00] AI получает perception
[00:02] AI возвращает: "Вижу Work Zone, нужно идти работать"
[00:02] 💭 "Вижу Work Zone, нужно идти работать" (субтитры появляются)
[00:03] ⏸️ Пауза 1s (delayBeforeActionExecution)
[00:03] 🎬 Действие: move_to "Work Zone"
[00:03] NPC начинает движение к Work Zone
[00:05] NPC достиг Work Zone, начал работать
[00:07] ⏸️ Пауза 2s (delayBeforeNextDecision)
[00:09] 🔄 Новый запрос к AI для следующего решения
```

## Troubleshooting

**Проблема:** TimingConfig не загружается автоматически
- **Решение:** Убедитесь что файл называется `TimingConfig.asset` и лежит в `Assets/Resources/`

**Проблема:** Изменения в TimingConfig не применяются
- **Решение:** Перезапустите Play Mode в Unity или назначьте TimingConfig вручную в Inspector

**Проблема:** Симуляция слишком медленная
- **Решение:** Уменьшите `delayBeforeActionExecution` и `delayBeforeNextDecision` до 0.3-0.5s

**Проблема:** Не успеваю прочитать мысли NPC
- **Решение:** Увеличьте `subtitleDisplayDuration` до 7-10s и `delayBeforeActionExecution` до 2-3s
