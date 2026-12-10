// TypeScript mirrors of the API's DTOs (camelCase JSON). Ids are GUID strings, dates are ISO strings.

export interface User {
  id: string;
  name: string;
  email: string;
  /** A person of a demo copy: everything in it is deleted when they log out. */
  isDemo?: boolean;
  /** False for someone invited to a group who hasn't signed up and confirmed their e-mail yet. */
  emailConfirmed?: boolean;
}

export interface RegisterRequest {
  name: string;
  email: string;
  password: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

/** Sign-up done: a code was e-mailed to confirm the address. */
export interface RegistrationResponse {
  email: string;
}

export interface AuthResponse {
  user: User;
  accessToken: string;
  expiresAt: string;
}

export interface GroupSummary {
  id: string;
  name: string;
  memberCount: number;
  /** ISO 4217 code, e.g. "BRL", or null until chosen. Every expense of the group is in this currency. */
  currency: string | null;
}

export interface Group {
  id: string;
  name: string;
  /** The member who manages the group: renames it, changes its currency, removes members, deletes it. */
  ownerUserId: string;
  members: User[];
  /**
   * ISO 4217 code, e.g. "BRL". Null until a member chooses it; expenses and payments need it.
   * Can only change while the group has no expenses or payments.
   */
  currency: string | null;
}

/**
 * How an expense is divided: the same for everyone taking part, given amounts, percentages
 * (adding up to 100) or shares (a couple 2, a single person 1).
 */
export type SplitMethod = 'Equal' | 'Exact' | 'Percentage' | 'Shares';

export interface ExpenseShare {
  userId: string;
  amount: number;
  /** What was entered for this person: the amount, percentage or shares. Null for an equal split. */
  value: number | null;
}

export interface SplitPart {
  userId: string;
  /** The amount (Exact), percentage (Percentage) or number of shares (Shares). Not sent for Equal. */
  value?: number;
}

export interface ExpenseSplit {
  method: SplitMethod;
  participants: SplitPart[];
}

export interface Expense {
  id: string;
  groupId: string;
  description: string;
  amount: number;
  /** yyyy-MM-dd */
  date: string;
  paidByUserId: string;
  splitMethod: SplitMethod;
  shares: ExpenseShare[];
}

export interface ExpenseRequest {
  description: string;
  amount: number;
  /** yyyy-MM-dd */
  date: string;
  paidByUserId: string;
  /** Who takes part and how. Without it, the expense is split equally among all members. */
  split?: ExpenseSplit;
}

/** Positive: the member is owed money. Negative: the member owes money. */
export interface MemberBalance {
  userId: string;
  name: string;
  amount: number;
}

export interface Transfer {
  fromUserId: string;
  fromName: string;
  toUserId: string;
  toName: string;
  amount: number;
}

export interface GroupBalances {
  groupId: string;
  balances: MemberBalance[];
  suggestedTransfers: Transfer[];
}

/** RFC 9457 error body returned by both APIs. */
export interface ProblemDetails {
  title?: string;
  status?: number;
  detail?: string;
  errors?: Record<string, string[]>;
}

/** "fromUserId paid toUserId", in the group's currency. */
export interface Settlement {
  id: string;
  groupId: string;
  fromUserId: string;
  toUserId: string;
  amount: number;
  /** yyyy-MM-dd */
  date: string;
}

export interface SettlementRequest {
  fromUserId: string;
  toUserId: string;
  amount: number;
  /** yyyy-MM-dd */
  date: string;
}
