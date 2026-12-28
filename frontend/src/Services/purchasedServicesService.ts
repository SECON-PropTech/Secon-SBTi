export type PurchasedServiceResponse = {
    reportId: string;
    accountNo: string;
    serviceLabel: string | null;
    serviceCategoryId: string | null;
    serviceCategoryName: string | null;
    periodFrom: string;
    periodTo: string;
    value: number;
    unit: "sek";
    measurementQuality: "measured" | "estimated";
    comment: string | null;
}

export type CreatePurchasedServiceRequest = {
    accountNo: string;
    periodFrom: string;
    periodTo: string;
    value: number;
    unit: "sek";
    measurementQuality: "measured" | "estimated";
    comment: string | null;
}



/**fetches the saved services for the selected reporting year */
export async function getPurchasedServices(
    year: string,
    signal: AbortSignal,
): Promise<PurchasedServiceResponse[]> {
    const query = new URLSearchParams({ year });
    const response = await fetch(`/api/purchased-services?${query}`, {
        credentials: "include",
        signal,
    });

    if (response.status === 401) {
        throw new Error("Logga in för att hämta tjänster.");
    }

    if (response.status === 403) {
        throw new Error("Du saknar behörighet att hämta tjänster.");
    }

    if (!response.ok) {
        throw new Error("Kunde inte hämta tjänster.");
    }

    return response.json();
}



/** Creates a service purchase and forwards validation messages from the API. */
export async function createPurchasedService(
    request: CreatePurchasedServiceRequest,
): Promise<PurchasedServiceResponse> {
    const response = await fetch("/api/purchased-services", {
        method: "POST",
        credentials: "include",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(request),
    });

    if (response.ok) return response.json();

    if (response.status === 401) {
        throw new Error("Logga in för att spara tjänsten.");
    }

    if (response.status === 403) {
        throw new Error("Du saknar behörighet att spara tjänsten.");
    }

    const problem: { errors?: Record<string, string[]>; message?: string } =
        await response.json().catch(() => ({}));
    const messages = Object.values(problem.errors ?? {}).flat();

    throw new Error(
        messages.join(" ") || problem.message || "Kunde inte spara tjänsten.",
    );
}

/**updates a saved service using its report ID and original accoutn */
export async function updatePurchasedService(
    service: PurchasedServiceResponse,
    request: Omit<CreatePurchasedServiceRequest, "accountNo">,
): Promise<PurchasedServiceResponse> {
    const query = new URLSearchParams({ accountNo: service.accountNo});
    const response = await fetch(
        "/api/purchased-services/" + encodeURIComponent(service.reportId) + "?" + query,
        {
            method: "PUT",
            credentials: "include",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(request),
        },
    );

    if (response.ok) return response.json();
    
    const problem: { errors?: Record<string, string[]>; message?: string } | null =
        await response.json().catch(() => null);
    const messages = Object.values(problem?.errors ?? {}).flat();
    throw new Error(messages.join(" ") || problem?.message || "Kunde inte spara ändringarna.");
}

export function serviceRowId(service: PurchasedServiceResponse) {
    return "service:" + service.reportId + ":" + service.accountNo;
}
