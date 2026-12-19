// One to-do in the list. What a person wrote is always set as text, never as HTML.
export function row(document, todo, actions) {
  const item = document.createElement('li');
  show();
  return item;

  function show() {
    const text = document.createElement('span');
    text.textContent = todo.text;
    item.replaceChildren(text, button('Edit', edit), button('Remove', () => actions.remove(todo)));
  }

  function edit() {
    const input = document.createElement('input');
    input.value = todo.text;
    input.maxLength = 500;
    input.setAttribute('aria-label', 'To-do');
    const save = () => actions.save(todo, input.value);
    item.replaceChildren(input, button('Save', save), button('Cancel', show));
    input.focus();
  }

  function button(label, act) {
    const made = document.createElement('button');
    made.textContent = label;
    made.setAttribute('aria-label', `${label}: ${todo.text}`);
    made.addEventListener('click', act);
    return made;
  }
}
