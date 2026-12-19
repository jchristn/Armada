import { randomBytes, randomUUID, scrypt, timingSafeEqual } from 'node:crypto';
import { promisify } from 'node:util';
import { Refused } from './refused.js';

const hash = promisify(scrypt);
const HASH_BYTES = 64;

export function openAccounts(store) {
  const accounts = (store.data.accounts ??= []);
  const sessions = new Map();
  const find = (email) => accounts.find((account) => account.email === email);

  function start(account) {
    const session = randomBytes(32).toString('hex');
    sessions.set(session, account);
    return session;
  }

  return {
    async signUp(email, password) {
      const address = clean(email);
      if (!/^[^\s@]+@[^\s@]+$/.test(address)) throw new Refused(400, 'Enter an email address.');
      if (typeof password !== 'string' || password.length < 8) throw new Refused(400, 'The password needs at least 8 characters.');
      const salt = randomBytes(16).toString('hex');
      const hashed = await hash(password, salt, HASH_BYTES);
      if (find(address)) throw new Refused(409, 'There is an account with this email. Sign in instead.');
      const account = { id: randomUUID(), email: address, salt, hash: hashed.toString('hex') };
      accounts.push(account);
      store.save();
      return start(account);
    },

    // A wrong email and a wrong password take the same time and get the same answer.
    async signIn(email, password) {
      const account = find(clean(email));
      const hashed = await hash(typeof password === 'string' ? password : '', account?.salt ?? 'nobody', HASH_BYTES);
      const expected = account ? Buffer.from(account.hash, 'hex') : Buffer.alloc(HASH_BYTES);
      if (!timingSafeEqual(hashed, expected) || !account) throw new Refused(401, 'The email or the password is wrong.');
      return start(account);
    },

    signOut(session) {
      sessions.delete(session);
    },

    who(session) {
      const account = sessions.get(session);
      if (!account) throw new Refused(401, 'Sign in first.');
      return account;
    }
  };
}

function clean(email) {
  return typeof email === 'string' ? email.trim().toLowerCase() : '';
}
