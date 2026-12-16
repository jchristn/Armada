/** Largest support attachment the onboarding service accepts (5 MB). */
export const MAX_ATTACHMENT_BYTES = 5 * 1024 * 1024;

/** Returns an error message when the file is over the limit, otherwise null. */
export function attachmentTooLarge(file: { size: number }): string | null {
  if (file.size > MAX_ATTACHMENT_BYTES) return 'That file is larger than 5 MB. Attach a smaller file.';
  return null;
}

/** Reads a file as base64, without the `data:` prefix. */
export function readFileAsBase64(file: Blob): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onerror = () => reject(reader.error ?? new Error('The file could not be read.'));
    reader.onload = () => {
      const result = String(reader.result ?? '');
      const comma = result.indexOf(',');
      resolve(comma >= 0 ? result.slice(comma + 1) : result);
    };
    reader.readAsDataURL(file);
  });
}
