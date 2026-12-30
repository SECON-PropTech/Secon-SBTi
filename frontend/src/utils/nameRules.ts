// Rules for the names of product groups, materials and treatments.

// "fläktar" becomes "Fläktar". The rest of the name stays as it was typed.
export function capitalizeFirst(name: string): string {
    return name.charAt(0).toLocaleUpperCase("sv") + name.slice(1);
}

// The error to show under the field, or null when the name is fine.
// "Plast" and "plast " count as the same name.
export function findNameError(name: string, existingNames: string[]): string | null {
    if (name.trim() === "") {
        return "Ange ett namn.";
    }

    const isTaken = existingNames.some((existing) => normalize(existing) === normalize(name));

    return isTaken ? "Namnet används redan." : null;
}

function normalize(name: string): string {
    return name.trim().toLocaleLowerCase("sv");
}

