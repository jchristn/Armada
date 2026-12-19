import { randomUUID } from 'node:crypto';
import { Refused } from './refused.js';

const MAX_TEXT = 500;

export function openTodos(store) {
  const todos = (store.data.todos ??= []);

  // The to-do of somebody else is answered like one that does not exist.
  function own(person, id) {
    const todo = todos.find((each) => each.id === id && each.owner === person.id);
    if (!todo) throw new Refused(404, 'This to-do is not there any more.');
    return todo;
  }

  return {
    list(person) {
      return todos.filter((todo) => todo.owner === person.id).map(show);
    },

    add(person, text) {
      const todo = { id: randomUUID(), owner: person.id, text: clean(text) };
      todos.push(todo);
      store.save();
      return show(todo);
    },

    edit(person, id, text) {
      const todo = own(person, id);
      todo.text = clean(text);
      store.save();
      return show(todo);
    },

    remove(person, id) {
      todos.splice(todos.indexOf(own(person, id)), 1);
      store.save();
    }
  };
}

function show({ id, text }) {
  return { id, text };
}

function clean(text) {
  const words = typeof text === 'string' ? text.trim() : '';
  if (words === '') throw new Refused(400, 'Write something first.');
  if (words.length > MAX_TEXT) throw new Refused(400, `A to-do has at most ${MAX_TEXT} characters.`);
  return words;
}
