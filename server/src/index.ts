import * as Colyseus from 'colyseus';
import 'dotenv/config';
import { createServer } from 'http';
import { MatchRoom } from './match/room.js';

const httpServer = createServer((req, res) => {
  if (req && req.method === 'GET' && req.url && req.url.startsWith('/health')) {
    res.writeHead(200, { 'content-type': 'application/json' });
    res.end(JSON.stringify({ ok: true }));
    return;
  }
});

const gameServer = new Colyseus.Server({ server: httpServer });
gameServer.define('match', MatchRoom);

const port = Number(process.env.PORT || 3000);
httpServer.listen(port, () => console.log('Server on', port));