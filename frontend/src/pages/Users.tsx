import { useEffect, useMemo, useState } from "react";
import type { User, UserActionOutcome, UserDetails, UsersOutcome } from "../types/user";
import { createUser, deleteUser, getUsers, removePassword, updateUser, setPassword} from "../Services/userService";
import { Search, UserRoundPlus } from "lucide-react";
import { getCurrentUser } from "../Services/authService";
import "../components/Users/Users.css";
import UserCard from "../components/Users/UserCard";
import UserPanel from "../components/Users/UserPanel";
import ConfirmDialog from "../components/Users/ConfirmDialog";
import PasswordDialog from "../components/Users/PasswordDialog";

//page for managing users

type Message = {
  kind: "success" | "error";
  text: string;
};


function fullName(user: { firstName: string; lastName: string }): string {
  return user.firstName + " " + user.lastName;
}

function Users() {
  const [list, setList] = useState<UsersOutcome | null>(null);
  const [message, setMessage] = useState<Message | null>(null);
  const [isWorking, setIsWorking] = useState(false);
  const [query, setQuery] = useState("");

  // used for the blue ring, so you can see which card is yours
  const [currentUserId, setCurrentUserId] = useState<string | null>(null);
  const [flashId, setFlashId] = useState<string | null>(null);

  const [panel, setPanel] = useState<{ user: User | null } | null>(null);
  const [passwordUser, setPasswordUser] = useState<User | null>(null);
  const [confirm, setConfirm] = useState<{ kind: "delete" | "removePassword"; user: User } | null>(null);

  useEffect(() => {
    getUsers().then(setList);
    getCurrentUser().then((user) => setCurrentUserId(user?.id ?? null));
}, []);

const users = useMemo(() => (list?.kind === "ok" ? list.data : []), [list]);

// Plain text search over name and email
const visible = useMemo(() => {
    const text = query.trim().toLowerCase();

    if (text === "") {
        return users;
    }

    return users.filter((user) =>
      (user.firstName + " " + user.lastName + " " + (user.email ?? "")).toLowerCase().includes(text)
    );
}, [users, query]);


  // Runs an action, shows how it went and reloads the list. Returns true if it worked.
  async function run(action: () => Promise<UserActionOutcome>, successText: string): Promise<boolean> {
    setIsWorking(true);
    setMessage(null);

    const result = await action();
    setMessage(result.kind === "ok"
      ? { kind: "success", text: successText }
      : { kind: "error", text: result.message });

    // Also after an error, since someone else may have changed the user.
    setList(await getUsers());
    setIsWorking(false);

    return result.kind === "ok";
  }

  async function handleSaveUser(details: UserDetails, password: string | null, existing: User | null) {
    const saved = existing === null
      ? await run(() => createUser(details, password), fullName(details) + " är skapad.")
      : await run(() => updateUser(existing.id, details), fullName(details) + " är sparad.");

    if (saved) {
      setPanel(null);

      // The create call does not give us the new id back so only a change can flash
      if (existing !== null) {
        setFlashId(existing.id);
      }
    }
  }

  async function handleSetPassword(user: User, password: string) {
    const saved = await run(
        () => setPassword(user.id, password),
        fullName(user) + " har fått ett nytt lösenord och kan logga in.");

    if (saved) {
        setPasswordUser(null);
        setFlashId(user.id);
    }
}

// Runs whichever action the open confirmation belongs to.
async function handleConfirm() {
    if (confirm === null) {
        return;
    }

    const user = confirm.user;

    if (confirm.kind === "delete") {
        await run(() => deleteUser(user.id), fullName(user) + " är borttagen.");
    } else {
        const saved = await run(() => removePassword(user.id), fullName(user) + " kan inte längre logga in.");

        if (saved) {
            setFlashId(user.id);
        }
    }

    setConfirm(null);
}


  return  (
    <div className="users-page">
        <div className="users-header">
            <div>
                <h1 className="users-title">Användare</h1>
                <p className="users-subtitle">
                    Hantera konton och användaruppgifter.
                </p>
            </div>

            <button
                type="button"
                className="users-primary-button"
                onClick={() => setPanel({ user: null })}
                disabled={isWorking}>
                <UserRoundPlus size={16}/>
                Ny användare
            </button>
        </div>

        {message !== null && (
            <div className={message.kind === "success" ? "alert alert-success" : "alert alert-danger"}>
                {message.text}
            </div>
        )}

        <div className="users-box">
            <div className="users-toolbar">
                <span className="users-count">{users.length} användare</span>

                <div className="users-search">
                    <Search size={16} className="users-search-icon"/>
                    <input
                        type="search"
                        aria-label="Sök användare"
                        placeholder="Sök namn eller e-post"
                        className="users-search-input"
                        value={query}
                        onChange={(event) => setQuery(event.target.value)}
                    />
                </div>
            </div>

            {list === null && <p className="users-empty">Hämtar användare ..</p>}

            {list?.kind === "error" && <div className="alert alert-danger mb-0 mt-3">{list.message}</div>}

            {list?.kind === "ok" && users.length === 0 && (
                <p className="users-empty">Inga användare ännu.</p>
            )}

            {list?.kind === "ok" && users.length > 0 && visible.length === 0 && (
                <p className="users-empty">
                    Inga användare matchar.{" "}
                    <button type="button" className="users-link-button" onClick={() => setQuery("")}>
                        Rensa sökning
                    </button>
                </p>
            )}

            {visible.length > 0 && (
                <div className="users-grid">
                    {visible.map((user) => (
                        <UserCard
                            key={user.id}
                            user={user}
                            isMe={user.id === currentUserId}
                            isFlashing={user.id === flashId}
                            isWorking={isWorking}
                            onEdit={() => setPanel({ user })}
                            onPassword={() => setPasswordUser(user)}
                            onRemovePassword={() => setConfirm({ kind: "removePassword", user })}
                            onDelete={() => setConfirm({ kind: "delete", user })}
                        />
                    ))}
                </div>
            )}
        </div>

        {panel !== null && (
            <UserPanel
                user={panel.user}
                isWorking={isWorking}
                onClose={() => setPanel(null)}
                onSave={handleSaveUser}/>
        )}

        {passwordUser !== null && (
            <PasswordDialog
                user={passwordUser}
                isWorking={isWorking}
                onClose={() => setPasswordUser(null)}
                onSave={handleSetPassword}/>
        )}

        {confirm !== null && (
            <ConfirmDialog
                title={confirm.kind === "delete"
                    ? "Ta bort " + fullName(confirm.user) + "?"
                    : "Ta bort lösenord?"}
                body={confirm.kind === "delete"
                    ? "Användaren försvinner och kan inte logga in. Det går inte att ångra."
                    : confirm.user.firstName + " kan inte logga in förrän ett nytt lösenord har angetts."}
                confirmText={confirm.kind === "delete" ? "Ta bort användare" : "Ta bort lösenord"}
                isWorking={isWorking}
                onCancel={() => setConfirm(null)}
                onConfirm={handleConfirm}/>
        )}
    </div>
  );
}

export default Users;
 

