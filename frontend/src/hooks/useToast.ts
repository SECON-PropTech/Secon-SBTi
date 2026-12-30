import { useEffect, useState } from "react";

// Used like useState. The text goes back to null after a few seconds, so the toast hides itself.
export function useToast(): [string | null, (text: string | null) => void] {
    const [toast, setToast] = useState<string | null>(null);

    useEffect(() => {
        if (toast === null) return;

        const timer = window.setTimeout(() => setToast(null), 4000);

        return () => window.clearTimeout(timer);
    }, [toast]);

    return [toast, setToast];
}

