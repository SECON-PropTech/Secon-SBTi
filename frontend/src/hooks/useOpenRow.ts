import { useEffect, useRef, useState } from "react";
import { useSearchParams } from "react-router-dom";

// Keeps the id of the last opened row in the address. for example ?year=2025&product=123,
// so a link can open the right row. The table decides itself which rows are open.
// The row needs its id as the id attribute in the HTML so the page can scroll to it.
export function useOpenRow(name: "product" | "row"): [string | null, (id: string | null) => void] {
    const [searchParams, setSearchParams] = useSearchParams();
    const openRow = searchParams.get(name);

    // The row in the link. The page scrolls to it once, as soon as the row is shown.
    const [linkedRow] = useState(openRow);
    const hasScrolled = useRef(false);

    useEffect(() => {
        if (hasScrolled.current || linkedRow === null || linkedRow !== openRow) return;

        const row = document.getElementById(linkedRow);
        if (row === null) return;

        hasScrolled.current = true;
        row.scrollIntoView({ block: "center" });
    });

    // null removes the row from the address
    function setOpenRow(id: string | null) {
        setSearchParams((current) => {
            const next = new URLSearchParams(current);
            if (id === null) {
                next.delete(name);
            } else {
                next.set(name, id);
            }
            return next;
        }, { replace: true });
    }

    return [openRow, setOpenRow];
}

