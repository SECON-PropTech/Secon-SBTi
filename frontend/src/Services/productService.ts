// Communicates with ProductsController in backend API
import type { CreateProductRequest, UpdateProductRequest } from "../types/product"
import { NO_PERMISSION_MESSAGE } from "../utils/noPermission.ts";

// Saves one product. Backend replaces all five fields, so all of them are always sent.
export function updateProduct(productId: string, body: UpdateProductRequest): Promise<void> {
    return putProduct("/api/products/" + productId, body);
}

// Saves only the product group. Allowed for anyone who may edit Scope 3.11 or 3.12.
export function updateProductGroup(productId: string, groupId: string): Promise<void> {
    return putProduct("/api/products/" + productId + "/group", { groupId });
}

async function putProduct(url: string, body: UpdateProductRequest | { groupId: string }): Promise<void> {
    let response: Response;
    try {
        response = await fetch(url, {
            method: "PUT",
            credentials: "include",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(body),
        });
    } catch {
        throw new Error("Kunde inte nå servern. Kontrollera anslutningen och försök igen.");
    }

    if (response.ok) {
        return;
    }

    //400 - the backend found something wrong. It sends one list of messages per field.
    if (response.status === 400) {
        let message = "Kunde inte spara. Kontrollera värdena.";

        try {
            message = firstErrorMessage(await response.json());
        } catch {
            //the answer wasnt json, so we keep the general message
        }
        throw new Error(message);
    }   

    if (response.status === 403) {
        throw new Error(NO_PERMISSION_MESSAGE);
    }

    if (response.status === 404) {
        throw new Error("Produkten finns inte längre. Ladda om sidan.")

    }
    throw new Error("Kunde inte spara (" + response.status + ")");   
}

//Picks out the first message from the backend
export function firstErrorMessage(problem: { errors?: Record<string, string[]> }): string {
    const fields = Object.keys(problem.errors ?? {});

    if (problem.errors && fields.length > 0) {
        return problem.errors[fields[0]][0];
    }
    return "Kunde inte spara. Kontrollera värdena.";
}

// Adds a product. Returns the id of the new product 
export async function createProduct(body: CreateProductRequest): Promise<string> {
    let response: Response;
    try {
        response = await fetch("/api/products", {
            method: "POST",
            credentials: "include",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(body),
        });
    } catch {
        throw new Error("Kunde inte nå servern. Kontrollera anslutningen och försök igen.");
    }

    if (response.ok) {
        const created = await response.json() as { id: string };
        return created.id;
    }

    //400 - a name or article number the backend refuses. One list of messages per field.
    if (response.status === 400) {
        let message = "Kunde inte spara. Kontrollera värdena.";

        try {
            message = firstErrorMessage(await response.json());
        } catch {
            //the answer wasnt json so we keep the general message
        }
        throw new Error(message);
    }

    if (response.status === 403) {
        throw new Error(NO_PERMISSION_MESSAGE);
    }

    throw new Error("Kunde inte skapa produkten (" + response.status + ")");
}

