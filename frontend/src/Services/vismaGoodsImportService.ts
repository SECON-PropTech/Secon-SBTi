import type { VismaGoodsImportOutcome, VismaGoodsImportResponse } from "../types/vismaGoodsImport";

const retryMessage = "Resultatet kunde inte bekräftas. " +
    "Förhandsgranska filen igen innan du försöker importera på nytt.";

export function previewVismaGoods(file: File): Promise<VismaGoodsImportOutcome> {
    return upload("/api/imports/visma-goods/preview", file);
}

export function importVismaGoods(file: File): Promise<VismaGoodsImportOutcome> {
    return upload("/api/imports/visma-goods", file);
}

async function upload(path: string, file: File): Promise<VismaGoodsImportOutcome> {
    const formData = new FormData();
    formData.append("file", file);

    let response: Response;
    try {
        // No Content-Type header, the browser sets it together with the boundary of the form.
        response = await fetch(path, {
            method: "POST",
            credentials: "include",
            body: formData,
        });
    } catch {
        return { kind: "error", message: retryMessage };
    }

    // 409 = the file has been imported before, 422 = another blocker. Both have the same body as the preview.
    if (response.ok || response.status === 409 || response.status === 422) {
        try {
            const data = await response.json() as VismaGoodsImportResponse;
            return response.ok ? { kind: "ok", data } : { kind: "blocked", data };
        } catch {
            return { kind: "error", message: retryMessage };
        }
    }

    if (response.status === 400) {
        const problem = await response.json().catch(() => null) as { errors?: { file?: string[] } } | null;
        return { kind: "error", message: problem?.errors?.file?.[0] ?? "Filen kunde inte läsas." };
    }

    if (response.status === 401) {
        return { kind: "error", message: "Du är inte inloggad. Logga in igen." };
    }

    if (response.status === 403) {
        return { kind: "error", message: "Du saknar behörighet att importera från Visma." };
    }

    if (response.status === 413) {
        return { kind: "error", message: "Filen är större än 10 MB." };
    }

    if (response.status >= 500) {
        const problem = await response.json().catch(() => null) as { detail?: unknown } | null;
        const detail = problem?.detail;
        return {
            kind: "error",
            message: typeof detail === "string" && detail.trim() ? detail : retryMessage,
        };
    }

    return { kind: "error", message: "Något gick fel: " + response.status };
}
