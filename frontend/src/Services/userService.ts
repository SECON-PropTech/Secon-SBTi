import type { User, UserCreateOutcome, UserActionOutcome, UserDetails, UsersOutcome } from "../types/user";

// Communicates with UsersController in the backend API

const serverUnreachable = "Kunde inte nå servern. Kontrollera att backend körs.";

export async function getUsers(): Promise<UsersOutcome> {
    let response: Response;
    try {
        response = await fetch("/api/users", { credentials: "include" });
    } catch {
        return { kind: "error", message: serverUnreachable };
    }

    if (response.ok) {
        return { kind: "ok", data: await response.json() as User[] };
    }

    return { kind: "error", message: await errorMessage(response) };
}

// A null password creates the user without one, so they can't log in until a password is set.
// Unlike the others this one reads the body, since the new id is needed to set their roles.
export async function createUser(details: UserDetails, password: string | null): Promise<UserCreateOutcome> {
    let response: Response;
    try {
        response = await fetch("/api/users", {
            method: "POST",
            credentials: "include",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ ...details, password }),
        });
    } catch {
        return { kind: "error", message: serverUnreachable };
    }

    if (response.ok) {
        const created = await response.json() as { id: string };
        return { kind: "ok", id: created.id };
    }

    return { kind: "error", message: await errorMessage(response) };
}

export function updateUser(id: string, details: UserDetails): Promise<UserActionOutcome> {
    return send(`/api/users/${id}`, "PUT", details);
}

export function setPassword(id: string, password: string): Promise<UserActionOutcome> {
    return send(`/api/users/${id}/password`, "PUT", { password });
}

export function removePassword(id: string): Promise<UserActionOutcome> {
    return send(`/api/users/${id}/password`, "DELETE");
}

export function deleteUser(id: string): Promise<UserActionOutcome> {
    return send(`/api/users/${id}`, "DELETE");
}

async function send(url: string, method: string, body?: unknown): Promise<UserActionOutcome> {
    let response: Response;
    try {
        response = await fetch(url, {
            method,
            credentials: "include",
            headers: body === undefined ? undefined : { "Content-Type": "application/json" },
            body: body === undefined ? undefined : JSON.stringify(body),
        });
    } catch {
        return { kind: "error", message: serverUnreachable };
    }

    if (response.ok) {
        return { kind: "ok" };
    }

    return { kind: "error", message: await errorMessage(response) };
}

async function errorMessage(response: Response): Promise<string> {
    if (response.status === 401) {
        return "Du är inte inloggad. Logga in igen.";
    }

    if (response.status === 403) {
        return "Du saknar behörighet att hantera användare.";
    }

    if (response.status === 404) {
        return "Användaren finns inte längre.";
    }

    const body = await response.json().catch(() => null) as
        { message?: string; errors?: Record<string, string[]> } | null;

    // 409: the email is taken, the user has saved data and can't be deleted,
    // or the user is the last one who can log in and manage users.
    if (body?.message) {
        return body.message;
    }

    // 400: one or more messages per field.
    if (body?.errors) {
        return Object.values(body.errors).flat().join(" ");
    }

    return "Något gick fel: " + response.status;
}
