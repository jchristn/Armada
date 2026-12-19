# To-do

One page where each person keeps a to-do list. It needs [Node.js](https://nodejs.org) 20 or later and nothing else.

```bash
npm start
npm test
```

`npm start` prints the address to open. `PORT` chooses another port than 3000.

Everything is kept in `data.json` in this folder; `TODO_DATA` names another file. A restart signs everybody out. The app
answers on this computer only. Do not put it on the internet as it is: it has no HTTPS and does not slow down somebody who
guesses passwords.
