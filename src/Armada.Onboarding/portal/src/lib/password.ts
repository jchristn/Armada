/** Minimum password length the Admiral accepts. */
export const MIN_PASSWORD_LENGTH = 8;

export const PASSWORD_RULES = `At least ${MIN_PASSWORD_LENGTH} characters.`;

export function passwordProblem(password: string, confirm?: string): string | null {
  if (password.length < MIN_PASSWORD_LENGTH) return `Use at least ${MIN_PASSWORD_LENGTH} characters.`;
  if (confirm !== undefined && password !== confirm) return 'The passwords do not match.';
  return null;
}
