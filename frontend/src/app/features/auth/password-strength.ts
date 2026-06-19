export interface PasswordStrength {
  /** 0 (empty) to 4 (strong). */
  score: number;
  label: string;
  /** CSS class for filled meter segments. */
  tone: 'on-weak' | 'on-fair' | 'on-strong';
}

/** Simple live strength heuristic: length + character variety. */
export function passwordStrength(password: string): PasswordStrength {
  if (!password) {
    return { score: 0, label: 'Enter a password', tone: 'on-weak' };
  }

  let score = 0;
  if (password.length >= 8) score++;
  if (password.length >= 12) score++;
  if (/[a-z]/.test(password) && /[A-Z]/.test(password)) score++;
  if (/\d/.test(password) && /[^a-zA-Z0-9]/.test(password)) score++;
  score = Math.max(1, score);

  if (score <= 1) return { score, label: 'Weak — use at least 8 characters', tone: 'on-weak' };
  if (score === 2) return { score, label: 'Fair — add length or symbols', tone: 'on-fair' };
  if (score === 3) return { score, label: 'Good', tone: 'on-strong' };
  return { score, label: 'Strong', tone: 'on-strong' };
}
