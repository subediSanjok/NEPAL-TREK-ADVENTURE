import WebSocket from 'ws';
const port = process.env.PORT || 3100;
const html = await (await fetch(`http://localhost:${port}/`)).text();
console.log('index html:', html.includes('Nepal Trek Adventure'));
const open = (name) => new Promise((res) => {
  const ws = new WebSocket(`ws://localhost:${port}/ws`);
  const got = new Set();
  ws.on('message', (d) => got.add(JSON.parse(d).t));
  ws.on('open', () => { ws.send(JSON.stringify({ t: 'join', name, color: '#ff0000' })); res({ ws, got }); });
});
const a = await open('A'), b = await open('B');
a.ws.send(JSON.stringify({ t: 'chat', text: 'hi' }));
await new Promise((r) => setTimeout(r, 800));
console.log('A got', [...a.got], 'B got', [...b.got]);
a.ws.close(); b.ws.close();
process.exit(0);
