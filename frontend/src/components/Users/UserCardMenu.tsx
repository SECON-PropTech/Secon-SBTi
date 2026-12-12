import { useEffect, useRef, useState } from "react";
import { MoreHorizontal } from "lucide-react";
import type { User } from "../../types/user";

type Props = {
    user: User;
    isMe: boolean;
    isWorking: boolean;
    onEdit: () => void;
    onPassword: () => void;
    onRemovePassword: () => void;
    onDelete: () => void;
};

// The three-dot menu in the corner of a card
function UserCardMenu({ user, isMe, isWorking, onEdit, onPassword, onRemovePassword, onDelete }: Props) {
    const [isOpen, setIsOpen] = useState(false);

    // Points at the whole menu so we can tell an outside click from an inside one
    const wrapper = useRef<HTMLDivElement>(null);

    useEffect(() => {
        // No listeners at all while the menu is closed
        if (!isOpen) {
            return;
        }

        function handleClick(event: MouseEvent) {
            if (wrapper.current !== null && !wrapper.current.contains(event.target as Node)) {
                setIsOpen(false);
            }
        }

        function handleKey(event: KeyboardEvent) {
            if (event.key === "Escape") {
                setIsOpen(false);
            }
        }

        document.addEventListener("mousedown", handleClick);
        document.addEventListener("keydown", handleKey);

        // Without this the listeners stack up every time the menu opens.
        return () => {
            document.removeEventListener("mousedown", handleClick);
            document.removeEventListener("keydown", handleKey);
        };
    }, [isOpen]);

    // Closes the menu first then runs the choice
    function choose(action: () => void) {
        setIsOpen(false);
        action();
    }

    return (
        <div className="users-menu" ref={wrapper}>
            <button
                type="button"
                className="users-icon-button"
                aria-label={"Åtgärder för " + user.firstName + " " + user.lastName}
                aria-haspopup="menu"
                aria-expanded={isOpen}
                onClick={() => setIsOpen(!isOpen)}
                disabled={isWorking}>

                <MoreHorizontal size={16}/>
            </button>

            {isOpen && (
                <div className="users-menu-list" role="menu">
                    <button type="button" role="menuitem" className="users-menu-item"
                        onClick={() => choose(onEdit)}>
                        Ändra
                    </button>

                    <button type="button" role="menuitem" className="users-menu-item"
                        onClick={() => choose(onPassword)}>
                        {user.isActivated ? "Byt lösenord" : "Sätt lösenord"}
                    </button>

                    {user.isActivated && (
                        <button type="button" role="menuitem" className="users-menu-item"
                            onClick={() => choose(onRemovePassword)}>
                            Ta bort lösenord
                        </button>
                    )}

                    <div className="users-menu-separator"/>

                    <button
                        type="button"
                        role="menuitem"
                        className="users-menu-item users-menu-item-danger"
                        disabled={isMe}
                        onClick={() => choose(onDelete)}>
                        {isMe ? "Du kan inte ta bort dig själv" : "Ta bort"}
                    </button>
                </div>
            )}
        </div>
    );
}

export default UserCardMenu;
