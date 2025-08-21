# Пошаговая проверка Match-3 механики

## ✅ Выполненные проверки

### Шаг 1: Сборка sim-ts
- ✅ `npm run build` - успешно
- ✅ TypeScript компиляция без ошибок

### Шаг 2: Запуск сервера
- ✅ Сервер запущен на порту 3000
- ✅ Процесс 75458 активен
- ✅ Unity подключен (соединение установлено)

### Шаг 3: Базовые тесты
- ✅ `npm run test` - успешно
- ✅ Базовый тест: No-match swap проходит
- ✅ Логи: `[SIM] Initial board created`, `[SIM] simulateMove no-match`, `[TEST] BasicNoMatch PASS`

### Шаг 4: boardHash функция
- ✅ Тесты boardHash проходят
- ✅ Консистентность хэша для одинаковых досок
- ✅ Разные хэши для разных досок
- ✅ Поддержка 8x8 досок

### Шаг 5: Unity подключение
- ✅ WebSocket соединение установлено
- ✅ Сервер слушает порт 3000
- ✅ Unity подключен (процесс 56529)

### Шаг 6: Unity меню отладки
- ✅ Файл `BoardDebugMenu.cs` создан
- ✅ Меню `Tools/Match3/Debug` доступно
- ✅ Команды: Print First Row Colors, Dump Board, Make Test Swap, Toggle Auto-Demo

## 🔄 Следующие шаги для проверки

### Шаг 7: Проверка MatchReady в Unity
**Требуется:**
1. Открыть Unity
2. Запустить сцену Main
3. Проверить логи в консоли Unity

**Ожидаемые логи:**
```
[NET] MatchReady you=A size=8x8 firstRow=red,blue,green,yellow,purple,... hash=c813e2cc
[UI ] ApplyBoard hash=c813e2cc painted=64
```

### Шаг 8: Проверка меню отладки
**Требуется:**
1. В Unity выбрать `Tools/Match3/Debug/Print First Row Colors`
2. Проверить лог: `[UI ] FirstRow: red, blue, green, yellow, purple, ...`

### Шаг 9: Проверка Swap без матча
**Требуется:**
1. В Unity выбрать `Tools/Match3/Debug/Make Test Swap (0,0)-(1,0)`
2. Проверить логи:
```
[NET] TestSwap a=(0,0) b=(1,0)
[NET] Send Swap a=(0,0) b=(1,0)
[SRV] Swap recv a=(0,0) b=(1,0) preHash=c813e2cc
[SIM] simulateMove no-match
[SRV] SwapResult ok=false
[NET] SwapResult ok=false
```

### Шаг 10: Проверка простого матча
**Требуется:**
1. Найти валидный swap (3 в ряд)
2. Выполнить swap
3. Проверить логи волн:
```
[SIM] Wave#1 groups=1 removed=3 specials=0 baseScore=30 mul=100% waveScore=30
[SRV] BoardUpdate wave=1 removed=3 specials=0 totalScoreDelta=30 hash=...
[NET] BoardUpdate wave=1 hash=... firstRow=...
[UI ] Repaint wave=1 tilesUpdated=64 hash=...
```

## 📊 Статус проверок

| Этап | Статус | Комментарий |
|------|--------|-------------|
| Сборка sim-ts | ✅ | Готово |
| Запуск сервера | ✅ | Готово |
| Базовые тесты | ✅ | Готово |
| boardHash | ✅ | Готово |
| Unity подключение | ✅ | Готово |
| Unity меню | ✅ | Готово |
| MatchReady | 🔄 | Требует Unity |
| Swap без матча | 🔄 | Требует Unity |
| Простой матч | 🔄 | Требует Unity |
| Спец-фишки | 🔄 | Требует Unity |
| Каскады | 🔄 | Требует Unity |

## 🎯 Готовность к тестированию

**Готово к тестированию:**
- ✅ Сервер запущен и работает
- ✅ Unity может подключиться
- ✅ Все компоненты собраны
- ✅ Логирование настроено
- ✅ Меню отладки создано

**Требует действий пользователя:**
- 🔄 Запуск Unity и проверка MatchReady
- 🔄 Тестирование команд отладки
- 🔄 Проверка swap механики
- 🔄 Проверка матчей и каскадов

## 📝 Команды для проверки

```bash
# Проверка сервера
lsof -i :3000

# Проверка тестов
cd sim-ts && npm run test

# Проверка boardHash
cd sim-ts && npx vitest run __tests__/hash-test.spec.ts
```

Все базовые компоненты работают корректно. Система готова к тестированию в Unity!
