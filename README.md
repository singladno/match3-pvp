# Match3 PvP (MVP)

Monorepo: Unity клиент, Colyseus сервер, детерминированный симулятор.

## Пакеты

- `client-unity/` — Unity LTS, Android/iOS.
- `server/` — Node.js + Colyseus (turn-based).
- `sim-ts/` — чистая логика match-3, PCG32 (seed/step).

## Быстрый старт

```bash
# Install pnpm globally
pnpm i -g pnpm || npm i -g pnpm

# Install dependencies
pnpm install

# Start development server
pnpm dev
```

## Available Scripts

### Server Management

- `pnpm dev` - Start development server with hot reload
- `pnpm build` - Build server for production
- `pnpm start` - Start production server
- `pnpm docker:run` - Start server with Docker
- `pnpm docker:stop` - Stop Docker containers

### Development

- `pnpm test` - Run tests
- `pnpm lint` - Run linting
- `pnpm smoke` - Run smoke tests
- `pnpm clean` - Clean build artifacts

For detailed server documentation, see [server/README.md](server/README.md).

## Сборка Android

GitHub Actions `ci-unity-android.yml`. Нужен `UNITY_LICENSE` (секрет), keystore секреты.

## Среда

см. `server/.env.example`
