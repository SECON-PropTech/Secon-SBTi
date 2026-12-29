import type { Role, RoleActionOutcome, RoleCreateOutcome, RoleRequest, RolesOutcome } from "../types/role";

// Communicates with RolesController API

const serverUnreachable = "Kunde inte nå servern. Kontrollera att backend körs.";

export async function getRoles(): Promise<RolesOutcome> {
    let response: Response;
    try {
        response = await fetch("/api/roles", { credentials: "include" });
    } catch {
        return { kind: "error", message: serverUnreachable };
    }

    if (response.ok) {
        return { kind: "ok", data: await response.json() as Role[] };
    }

    return { kind: "error", message: await errorMessage(response) };
}

// answers 201 with the whole role so the new id comes back without another request
export async function createRole(body: RoleRequest): Promise<RoleCreateOutcome> {
    let response: Response;
    try {
        response = await fetch("/api/roles", {
            method: "POST",
            credentials: "include",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(body),
        });
    } catch {
        return { kind: "error", message: serverUnreachable };
    }

    if (response.ok) {
        return { kind: "ok", role: await response.json() as Role };
    }

    return { kind: "error", message: await errorMessage(response) };
}

// Replaces the users whole set of roles, every role they should keep must be sent.
export async function setUserRoles(userId: string, roleIds: string[]): Promise<RoleActionOutcome> {
    let response: Response;
    try {
        response = await fetch(`/api/users/${userId}/roles`, {
            method: "PUT",
            credentials: "include",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ roleIds }),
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
        return "Du saknar behörighet att hantera roller.";
    }

    if (response.status === 404) {
        return "Rollen finns inte längre.";
    }

    const body = await response.json().catch(() => null) as
        { message?: string; errors?: Record<string, string[]> } | null;

    // 409 the name is taken, or this was the last user who can manage roles.
    if (body?.message) {
        return body.message;
    }

    // 400 one or more messages per field.
    if (body?.errors) {
        return Object.values(body.errors).flat().join(" ");
    }

    return "Något gick fel: " + response.status;
}

