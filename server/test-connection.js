const WebSocket = require('ws');

console.log('Testing WebSocket connection to server...');

const ws = new WebSocket('ws://localhost:3000');

ws.on('open', function open() {
  console.log('✅ Connected to server');
  
  // Join the match room
  ws.send(JSON.stringify({
    type: 'join',
    room: 'match'
  }));
});

ws.on('message', function message(data) {
  const msg = JSON.parse(data);
  console.log('📨 Received message:', msg.type);
  
  if (msg.type === 'MatchReady') {
    console.log('✅ MatchReady received!');
    console.log('   - you:', msg.you);
    console.log('   - size:', msg.size);
    console.log('   - boardHash:', msg.boardHash);
    console.log('   - boardColors length:', msg.boardColors.length);
    
    // Check hash consistency
    const colors = msg.boardColors;
    const expectedHash = require('../sim-ts/dist/src/sim/util.js').boardHash(colors, msg.size.w, msg.size.h);
    console.log('   - expected hash:', expectedHash);
    console.log('   - hash match:', msg.boardHash === expectedHash ? '✅' : '❌');
    
    ws.close();
  }
});

ws.on('error', function error(err) {
  console.log('❌ WebSocket error:', err.message);
});

ws.on('close', function close() {
  console.log('🔌 Connection closed');
});
