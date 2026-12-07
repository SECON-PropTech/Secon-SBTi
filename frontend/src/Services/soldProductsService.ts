// API functions for fetching sold products, groups, materials and period entries.

import type {
    SoldProducts,
    ProductGroup,
    ProductMaterials,
    ProductPeriodEntry,
    UpdateProductPeriodEntry,
} from "../types/soldProducts";
import { NO_PERMISSION_MESSAGE } from "../utils/noPermission.ts";

// Fetch all product groups.
export async function getProductGroups(): Promise<ProductGroup[]> {
    const response = await fetch("/api/product-groups", {
        method: "GET",
        credentials: "include",
    });

    if (response.status === 403) {
        throw new Error(NO_PERMISSION_MESSAGE);
    }

    if (!response.ok) {
        throw new Error("Kunde inte hämta produktgrupper. Ladda om sidan.");
    }

    return await response.json() as ProductGroup[];
}

// Fetch all products with their registered materials and treatments.
export async function getAllProductMaterials(): Promise<ProductMaterials[]> {
    const response = await fetch("/api/product-materials", {
        method: "GET",
        credentials: "include",
    });

    if (response.status === 403) {
        throw new Error(NO_PERMISSION_MESSAGE);
    }

    if (!response.ok) {
        throw new Error("Kunde inte hämta produktmaterial");
    }

    return await response.json() as ProductMaterials[];
}

// Fetch period entries for a specific product and year.
export async function getProductPeriod(
    productId: string,
    year: number
): Promise<ProductPeriodEntry[]> {
    const response = await fetch(
        `/api/material-lines?productId=${productId}&year=${year}`,
        {
            method: "GET",
            credentials: "include",
        }
    );

    if (response.status === 403) {
        throw new Error(NO_PERMISSION_MESSAGE);
    }

    if (!response.ok) {
        throw new Error("Kunde inte hämta produktens periodposter");
    }

    return await response.json() as ProductPeriodEntry[];
}

// Fetch all sold products and their basic information.
export async function getSoldProducts(): Promise<SoldProducts[]> {
    const response = await fetch("/api/products", {
        method: "GET",
        credentials: "include",
    });

    if (response.status === 403) {
        throw new Error(NO_PERMISSION_MESSAGE);
    }

    if (!response.ok) {
        throw new Error("Kunde inte hämta produkter");
    }

    return await response.json() as SoldProducts[];
}

// Updates an existing period entry in the backend.
export async function updateProductPeriodEntry(
    productId: string,
    entryId: string,
    data: UpdateProductPeriodEntry
): Promise<void> {
    const response = await fetch(`/api/material-lines/${entryId}`, {
        method: "PUT",
        credentials: "include",
        headers: {
            "Content-Type": "application/json",
        },
        body: JSON.stringify({
            productId,
            ...data,
        }),
    });

    if (response.status === 403) {
        throw new Error(NO_PERMISSION_MESSAGE);
    }

    if (!response.ok) {
        throw new Error("Kunde inte uppdatera periodregistreringen");
    }
}