import { useEffect } from "react";

// Hides the scrollbar of the page while the component is shown, only its own is left
export function useScrollLock() {
    useEffect(() => {
        // The page gets wider without its scrollbar. The same space is added so nothing jumps sideways
        const scrollbarWidth = window.innerWidth - document.documentElement.clientWidth;

        document.body.style.overflow = "hidden";
        document.body.style.paddingRight = scrollbarWidth + "px";

        return () => {
            document.body.style.overflow = "";
            document.body.style.paddingRight = "";
        };
    }, []);
}
