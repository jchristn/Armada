import { readFileSync, renameSync, writeFileSync } from 'node:fs';

// Everything the app remembers, in one JSON file.
export function openStore(file) {
  let data = {};
  try {
    data = JSON.parse(readFileSync(file, 'utf8'));
  } catch (error) {
    if (error.code !== 'ENOENT') throw error;
  }

  return {
    data,
    save() {
      // Written beside the file first, so that a crash never leaves half a file.
      writeFileSync(`${file}.new`, JSON.stringify(data, null, 2), { mode: 0o600 });
      renameSync(`${file}.new`, file);
    }
  };
}
