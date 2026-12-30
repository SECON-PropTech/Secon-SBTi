import { useEffect, useState } from "react";
import { getCurrentUser } from "../Services/authService";
import type { Permission } from "../types/role";

// What the logged-in user may do, used to grey out buttons
export function usePermissions() {
    // "unknown" when they couldn't be read. Everything is then open and the backend decides.
    const [permissions, setPermissions] = useState<Permission[] | "loading" | "unknown">("loading");

    useEffect(() => {
        getCurrentUser()
            .then((user) => setPermissions(user?.permissions ?? "unknown"))
            .catch(() => setPermissions("unknown"));
    }, []);

    function can(permission: Permission): boolean {
        return permissions === "unknown" || (permissions !== "loading" && permissions.includes(permission));
    }

    return { can, isLoading: permissions === "loading" };
}

