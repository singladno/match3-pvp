# Match3 PvP Server

A Colyseus-based multiplayer server for the Match3 PvP game.

## Quick Start

### Development
```bash
# Install dependencies
pnpm install

# Start development server with hot reload
pnpm dev

# Or from the root directory
pnpm dev:server
```

### Production
```bash
# Build the server
pnpm build

# Start production server
pnpm start
```

## Available Scripts

### Development
- `pnpm dev` - Start development server with hot reload
- `pnpm start:dev` - Start server directly with tsx (no build required)
- `pnpm test` - Run tests
- `pnpm test:watch` - Run tests in watch mode
- `pnpm smoke` - Run smoke tests

### Building
- `pnpm build` - Build TypeScript to JavaScript
- `pnpm clean` - Clean build artifacts
- `pnpm clean:all` - Clean everything including node_modules

### Docker
- `pnpm docker:build` - Build Docker image
- `pnpm docker:run` - Start server with Docker Compose
- `pnpm docker:stop` - Stop Docker containers
- `pnpm docker:logs` - View Docker logs
- `pnpm docker:restart` - Restart Docker containers
- `pnpm docker:rebuild` - Rebuild and restart Docker containers

### Code Quality
- `pnpm lint` - Run ESLint
- `pnpm lint:fix` - Fix ESLint issues automatically

## Environment Variables

Create a `.env` file in the server directory:

```env
# Server configuration
PORT=3000
NODE_ENV=development

# Optional: Custom server settings
# COLYSEUS_MONITOR_PORT=2567
# COLYSEUS_MONITOR_PASSWORD=your_password
```

## Docker Deployment

### Using Docker Compose (Recommended)
```bash
# Start the server
pnpm docker:run

# View logs
pnpm docker:logs

# Stop the server
pnpm docker:stop
```

### Manual Docker
```bash
# Build image
docker build -t match3-pvp-server .

# Run container
docker run -p 3000:3000 match3-pvp-server
```

## API Endpoints

- `ws://localhost:3000` - WebSocket endpoint for game connections
- `http://localhost:3000` - HTTP endpoint (for health checks)

## Game Rooms

- `match` - Main game room for Match3 PvP matches

## Development

### Project Structure
```
server/
├── src/
│   ├── index.ts          # Server entry point
│   └── match/
│       └── room.ts       # Game room logic
├── scripts/
│   └── smoke.ts          # Smoke tests
├── Dockerfile            # Docker configuration
├── docker-compose.yml    # Docker Compose configuration
└── tsconfig.json         # TypeScript configuration
```

### Adding New Features
1. Create new room types in `src/` directory
2. Update `src/index.ts` to register new rooms
3. Add tests in `scripts/` or create a `tests/` directory
4. Update this README with new endpoints/features

## Troubleshooting

### Common Issues

**Port already in use:**
```bash
# Find process using port 3000
lsof -i :3000

# Kill the process
kill -9 <PID>
```

**Docker issues:**
```bash
# Clean up Docker
docker system prune -a

# Rebuild from scratch
pnpm docker:rebuild
```

**TypeScript compilation errors:**
```bash
# Clean and rebuild
pnpm clean
pnpm build
```

## Contributing

1. Follow the existing code style
2. Add tests for new features
3. Update documentation
4. Run linting before committing: `pnpm lint:fix`
