const find = (id) => document.getElementById(id);

async function call(method, path, body) {
  const response = await fetch(path, { method, headers: { 'content-type': 'application/json' }, body: body && JSON.stringify(body) });
  const answer = await response.json();
  if (response.ok) return answer;
  throw Object.assign(new Error(answer.error), { status: response.status });
}

// Runs what a click asks for and shows what went wrong.
function on(element, event, act) {
  element.addEventListener(event, async (happened) => {
    happened.preventDefault();
    find('message').textContent = '';
    try {
      await act();
    } catch (error) {
      find('message').textContent = error.message;
    }
  });
}

async function show() {
  let person = null;
  try {
    person = await call('GET', '/api/session');
  } catch (error) {
    if (error.status !== 401) throw error;
  }
  find('sign-in').hidden = person !== null;
  find('home').hidden = person === null;
  if (person) find('who').textContent = person.email;
}

async function enter(path) {
  if (!find('sign-in').reportValidity()) return;
  await call('POST', path, { email: find('email').value, password: find('password').value });
  find('sign-in').reset();
  await show();
}

on(find('sign-in'), 'submit', () => enter('/api/session'));
on(find('sign-up'), 'click', () => enter('/api/accounts'));
on(find('sign-out'), 'click', async () => {
  await call('DELETE', '/api/session');
  await show();
});

show().catch((error) => { find('message').textContent = error.message; });
