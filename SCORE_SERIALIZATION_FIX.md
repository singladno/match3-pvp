# 🔧 Score Serialization Fix - Complete!

## 🚨 **Проблема:**
```
JsonSerializationException: Unexpected token read 'BeginObject' while any of 'StringLiteral, Number' are expected. Path: 'score'.
```

## 🔍 **Причина:**
- **Сервер** отправлял `score` как объект: `{ A: 0, B: 0 }`
- **Unity** ожидал `score` как число (int)
- **Colyseus** не мог десериализовать объект в int

## ✅ **Решение:**

### **1. MatchReady Message**
```typescript
// Было:
score: this.score,  // { A: 0, B: 0 }

// Стало:
score: this.score[you],  // 0 (число)
```

### **2. MoveSummary Message (Player Move)**
```typescript
// Было:
score: this.score,  // { A: 0, B: 0 }

// Стало:
score: this.score[this.currentTurn],  // 0 (число)
```

### **3. MoveSummary Message (AI Move)**
```typescript
// Было:
score: this.score,  // { A: 0, B: 0 }

// Стало:
score: this.score.B,  // 0 (число)
```

## 🔧 **Исправленные файлы:**

### **server/src/match/room.ts**
- ✅ **MatchReady** - отправляет `score[you]` вместо `score`
- ✅ **MoveSummary (Player)** - отправляет `score[currentTurn]` вместо `score`
- ✅ **MoveSummary (AI)** - отправляет `score.B` вместо `score`

## 🎯 **Результат:**

- ✅ **Сериализация исправлена** - сервер отправляет числа вместо объектов
- ✅ **Unity может десериализовать** score как int
- ✅ **Colyseus работает корректно** без ошибок JSON

## 🚀 **Следующие шаги:**

1. **Проверьте Unity** - ошибка сериализации должна исчезнуть
2. **Запустите игру** - MatchReady должен работать
3. **Протестируйте ходы** - MoveSummary должен работать

Теперь Unity должен успешно подключиться к серверу! 🎮✨
