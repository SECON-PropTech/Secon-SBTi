import { useState } from "react";
import { useSearchParams } from "react-router-dom";

// The first year in YearPicker
const FIRST_YEAR = 2020;

// The year in the address or this year when it is missing or not in YearPicker.
function readYear(value: string | null): number {
    const year = Number(value);
    const thisYear = new Date().getFullYear();

    return Number.isInteger(year) && year >= FIRST_YEAR && year <= thisYear ? year : thisYear;
}

// Used like useState but the year is also kept in the address (?year=2025),
// so it is still there when the page is reloaded.
export function useYear(): [number, (year: number) => void] {
    const [searchParams, setSearchParams] = useSearchParams();
    const [year, setYear] = useState(() => readYear(searchParams.get("year")));

    function changeYear(newYear: number) {
        setYear(newYear);

        // replace: a changed year is not a step of its own for the back button
        setSearchParams({ year: String(newYear) }, { replace: true });
    }

    return [year, changeYear];
}

