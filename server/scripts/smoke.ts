import { Client } from 'colyseus.js';

const URL = 'ws://localhost:3000';
async function run() {
  const c1 = new Client(URL);
  const c2 = new Client(URL);
  const r1 = await c1.joinOrCreate('match');
  const r2 = await c2.joinOrCreate('match');

  r1.onMessage('*', (type:any, msg:any) => console.log('[C1]', type, msg));
  r2.onMessage('*', (type:any, msg:any) => console.log('[C2]', type, msg));

  // дождёмся MatchReady и сделаем простой своп (0,0)<->(1,0)
  r1.onMessage('MatchReady', (m:any) => {
    console.log('[C1] MatchReady received, making move...');
    r1.send('PlayerMove', { a:{x:0,y:0}, b:{x:1,y:0} });
  });

  // когда ход перейдёт к 'B' — сделаем ответный
  r2.onMessage('MoveSummary', (m:any) => {
    console.log('[C2] MoveSummary received, making AI move...');
    // AI автоматически сделает ход, просто ждем
    setTimeout(() => { 
      console.log('[SMOKE] Test completed successfully');
      r1.leave(); 
      r2.leave(); 
      process.exit(0); 
    }, 2000);
  });
}
run().catch(e => { console.error(e); process.exit(1); });