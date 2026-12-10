// TypeScript mirrors of the API's DTOs (camelCase JSON). Ids are GUID strings, dates are ISO strings.

export interface User {
  id: string;
  name: string;
  email: string;
  /** A person of a demo copy: everything in it is deleted when they log out. */
  isDemo?: boolean;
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
  createdByUserId: string;
  members: User[];
  /**
   * ISO 4217 code, e.g. "BRL". Null until a member chooses it; expenses and payments need it.
   * Can only change while the group has no expenses or payments.
   */
  currency: string | null;
}

export interface ExpenseShare {
  userId: string;
  amount: number;
}

export interface Expense {
  id: string;
  groupId: string;
  description: string;
  amount: number;
  /** yyyy-MM-dd */
  date: string;
  paidByUserId: string;
  shares: ExpenseShare[];
}

export interface ExpenseRequest {
  description: string;
  amount: number;
  /** yyyy-MM-dd */
  date: string;
  paidByUserId: string;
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
