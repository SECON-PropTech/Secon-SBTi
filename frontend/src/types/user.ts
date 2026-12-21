// A user as listed by GET /api/users.
export type User = {
    id: string;
    firstName: string;
    lastName: string;
    email: string | null;
    // False when the user has no password, and so can't log in.
    isActivated: boolean;
    roleIds: string[];
};

export type UserDetails = {
    firstName: string;
    lastName: string;
    email: string;
};

export type UsersOutcome =
    | { kind: "ok"; data: User[] }
    | { kind: "error"; message: string };

export type UserActionOutcome =
    | { kind: "ok" }
    | { kind: "error"; message: string };

// Create answers 201 with the new user, and the id is needed to set their roles.
export type UserCreateOutcome =
    | { kind: "ok"; id: string }
    | { kind: "error"; message: string };

