import type {
    ServiceAccountDefaultsResult,
    ServiceAccountDraft,
    ServiceAccountMapping,
    ServiceAccountsOutcome,
    ServiceCategory,
} from "../types/serviceAccounts";
import { NO_PERMISSION_MESSAGE } from "../utils/noPermission";

// Communicates with ServiceAccountMappingsController and ServiceCategoriesController in the backend API

const serverUnreachable = "Kunde inte nå servern. Kontrollera att backend körs.";

export function getServiceCategories(): Promise<ServiceAccountsOutcome<ServiceCategory[]>> {
    return send<ServiceCategory[]>("/api/service-categories", "GET");
}

export function getServiceAccounts(): Promise<ServiceAccountsOutcome<ServiceAccountMapping[]>> {
    return send<ServiceAccountMapping[]>("/api/service-account-mappings", "GET");
}

export function createServiceAccount(accountNo: string, draft: ServiceAccountDraft): Promise<ServiceAccountsOutcome<null>> {
    return send<null>("/api/service-account-mappings", "POST", { accountNo, ...draft });
}

export function updateServiceAccount(accountNo: string, draft: ServiceAccountDraft): Promise<ServiceAccountsOutcome<null>> {
    return send<null>(`/api/service-account-mappings/${encodeURIComponent(accountNo)}`, "PUT", draft);
}

export function deleteServiceAccount(accountNo: string): Promise<ServiceAccountsOutcome<null>> {
    return send<null>(`/api/service-account-mappings/${encodeURIComponent(accountNo)}`, "DELETE");
}

// Adds the 26 service categories and Secon's accounts from 2025, where they are missing.
export function addDefaultServiceAccounts(): Promise<ServiceAccountsOutcome<ServiceAccountDefaultsResult>> {
    return send<ServiceAccountDefaultsResult>("/api/service-account-mappings/defaults", "POST");
}

// data is null for answers without a body (204) and when the caller doesn't need it.
async function send<T>(url: string, method: string, body?: unknown): Promise<ServiceAccountsOutcome<T>> {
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

    if (!response.ok) {
        return { kind: "error", message: await errorMessage(response) };
    }

    const data = response.status === 204 ? null : await response.json().catch(() => null);

    return { kind: "ok", data: data as T };
}

async function errorMessage(response: Response): Promise<string> {
    if (response.status === 401) {
        return "Du är inte inloggad. Logga in igen.";
    }

    if (response.status === 403) {
        return NO_PERMISSION_MESSAGE;
    }

    const body = await response.json().catch(() => null) as
        { message?: string; errors?: Record<string, string[]> } | null;

    // 404 and 409: the account is no longer mapped, or purchased services are registered on it.
    if (body?.message) {
        return body.message;
    }

    // 400: one or more messages per field.
    if (body?.errors) {
        return Object.values(body.errors).flat().join(" ");
    }

    return "Något gick fel: " + response.status;
}
