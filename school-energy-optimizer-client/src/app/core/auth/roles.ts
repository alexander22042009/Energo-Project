/** Role names exactly as the API sends them (RoleNames.cs). */
export const Roles = {
  Administrator: 'Administrator',
  Director: 'Director',
  Analyst: 'Analyst',
  Operator: 'Operator',
} as const;

export type Role = (typeof Roles)[keyof typeof Roles];

export const ROLE_LABELS: Record<Role, string> = {
  Administrator: 'Администратор',
  Director: 'Ръководител',
  Analyst: 'Анализатор',
  Operator: 'Оператор',
};
