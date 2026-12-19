import { createApp } from './server.js';

const app = createApp(process.env.TODO_DATA ?? 'data.json');
app.listen(Number(process.env.PORT ?? 3000), '127.0.0.1', () => {
  console.log(`Open http://127.0.0.1:${app.address().port}`);
});
