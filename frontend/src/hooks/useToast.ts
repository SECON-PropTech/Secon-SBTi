import { useEffect, useState } from "react";

// Used like useState. The text goes back to null after a few seconds, so the toast hides itself.
export function useToast(duration = 4000): [string | null, (text: string | null) => void] {
    const [toast, setToast] = useState<string | null>(null);

    useEffect(() => {
        if (toast === null) return;

        const timer = window.setTimeout(() => setToast(null), duration);

        return () => window.clearTimeout(timer);
    }, [toast, duration]);

    return [toast, setToast];
}

