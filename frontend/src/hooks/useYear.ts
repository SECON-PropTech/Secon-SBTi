import { useEffect, useState } from "react";
import { useSearchParams } from "react-router-dom";

// The first year in YearPicker
const FIRST_YEAR = 2020;

// The year in the address or null when it is missing or not in YearPicker.
function readYear(value: string | null): number | null {
    const year = Number(value);

    return Number.isInteger(year) && year >= FIRST_YEAR && year <= new Date().getFullYear() ? year : null;
}

// Used like useState but the year is also kept in the address (?year=2025),
// so it is still there when the page is reloaded or the address is shared
// canRead = false keeps the year out of the address, for a user who may not see the page
export function useYear(canRead = true): [number, (year: number) => void] {
    const [searchParams, setSearchParams] = useSearchParams();
    const yearInUrl = readYear(searchParams.get("year"));
    const [year, setYear] = useState(yearInUrl ?? new Date().getFullYear());

    // Adds the year when it is missing, for example when the page is opened from the menu
    useEffect(() => {
        if (!canRead || yearInUrl !== null) return;

        setSearchParams((current) => {
            const next = new URLSearchParams(current);
            next.set("year", String(year));
            return next;
        }, { replace: true });
    }, [canRead, yearInUrl, year, setSearchParams]);

    function changeYear(newYear: number) {
        setYear(newYear);

        // Only the year is kept, an open row belongs to the year before.
        // replace: a changed year is not a step of its own for the back button
        setSearchParams({ year: String(newYear) }, { replace: true });
    }

    return [year, changeYear];
}


