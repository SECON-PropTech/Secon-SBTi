import { useEffect, useMemo, useState, type FormEvent } from "react";
import type { User, UserActionOutcome, UserDetails, UsersOutcome } from "../types/user";
import { createUser, deleteUser, getUsers, removePassword, setPassword, updateUser } from "../Services/userService";
import { Search, UserRoundPlus } from "lucide-react";
import { getCurrentUser } from "../Services/authService";
import "../components/Users/Users.css";

//page for managing users

type Message = {
  kind: "success" | "error";
  text: string;
};

const emptyDetails: UserDetails = { firstName: "", lastName: "", email: "" };

function fullName(user: { firstName: string; lastName: string }): string {
  return `${user.firstName} ${user.lastName}`;
}

function Users() {
  const [list, setList] = useState<UsersOutcome | null>(null);
  const [message, setMessage] = useState<Message | null>(null);
  const [isWorking, setIsWorking] = useState(false);
  const [query, setQuery] = useState("");

  // used for the blue ring, so you can see which card is yours
  const [currentUserId, setCurrentUserId] = useState<string | null>(null);

  const [newDetails, setNewDetails] = useState<UserDetails>(emptyDetails);
  const [newPassword, setNewPassword] = useState("");

  // The user whose names and email are being edited.
  const [editingId, setEditingId] = useState<string | null>(null);
  const [editDetails, setEditDetails] = useState<UserDetails>(emptyDetails);

  // The user who is getting a new password.
  const [passwordUserId, setPasswordUserId] = useState<string | null>(null);
  const [passwordValue, setPasswordValue] = useState("");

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
        `${user.firstName} ${user.lastName} ${user.email ?? ""}`.toLowerCase().includes(text)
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

  async function handleCreate(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();

    const password = newPassword === "" ? null : newPassword;
    const created = await run(() => createUser(newDetails, password), `${fullName(newDetails)} är skapad.`);

    if (created) {
      setNewDetails(emptyDetails);
      setNewPassword("");
    }
  }

  function startEdit(user: User) {
    setPasswordUserId(null);
    setEditingId(user.id);
    setEditDetails({ firstName: user.firstName, lastName: user.lastName, email: user.email ?? "" });
  }

  async function handleSaveEdit(user: User) {
    const saved = await run(() => updateUser(user.id, editDetails), `${fullName(editDetails)} är sparad.`);

    if (saved) {
      setEditingId(null);
    }
  }

  function startSetPassword(user: User) {
    setEditingId(null);
    setPasswordUserId(user.id);
    setPasswordValue("");
  }

  async function handleSetPassword(e: FormEvent<HTMLFormElement>, user: User) {
    e.preventDefault();

    const saved = await run(
      () => setPassword(user.id, passwordValue),
      `${fullName(user)} har fått ett nytt lösenord och kan logga in.`);

    if (saved) {
      setPasswordUserId(null);
      setPasswordValue("");
    }
  }

  async function handleRemovePassword(user: User) {
    const confirmed = window.confirm(
      `Ta bort lösenordet för ${fullName(user)}?\n` +
      "Användaren loggas ut och kan inte logga in förrän ett nytt lösenord har satts."
    );

    if (!confirmed) return;

    await run(() => removePassword(user.id), `${fullName(user)} kan inte längre logga in.`);
  }

  async function handleDelete(user: User) {
    const confirmed = window.confirm(`Ta bort ${fullName(user)}? Det går inte att ångra.`);

    if (!confirmed) return;

    await run(() => deleteUser(user.id), `${fullName(user)} är borttagen.`);
  }

  function renderEditRow(user: User) {
    return (
      <tr key={user.id}>
        <td>
          <div className="d-flex gap-2">
            <input
              aria-label="Förnamn"
              className="form-control form-control-sm"
              value={editDetails.firstName}
              onChange={(e) => setEditDetails({ ...editDetails, firstName: e.target.value })}
              disabled={isWorking}
            />
            <input
              aria-label="Efternamn"
              className="form-control form-control-sm"
              value={editDetails.lastName}
              onChange={(e) => setEditDetails({ ...editDetails, lastName: e.target.value })}
              disabled={isWorking}
            />
          </div>
        </td>
        <td>
          <input
            type="email"
            aria-label="E-post"
            className="form-control form-control-sm"
            value={editDetails.email}
            onChange={(e) => setEditDetails({ ...editDetails, email: e.target.value })}
            disabled={isWorking}
          />
        </td>
        <td>{user.isActivated ? "Ja" : "Nej"}</td>
        <td>
          <div className="d-flex gap-2">
            <button type="button" className="btn btn-sm btn-primary" onClick={() => handleSaveEdit(user)} disabled={isWorking}>
              Spara
            </button>
            <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => setEditingId(null)} disabled={isWorking}>
              Avbryt
            </button>
          </div>
        </td>
      </tr>
    );
  }

  function renderRow(user: User) {
    return (
      <tr key={user.id}>
        <td>{fullName(user)}</td>
        <td>{user.email ?? "–"}</td>
        <td>{user.isActivated ? "Ja" : "Nej"}</td>
        <td>
          {user.id === passwordUserId ? (
            <form className="d-flex gap-2" onSubmit={(e) => handleSetPassword(e, user)}>
              <input
                type="password"
                aria-label="Nytt lösenord"
                placeholder="Nytt lösenord"
                autoComplete="new-password"
                className="form-control form-control-sm"
                value={passwordValue}
                onChange={(e) => setPasswordValue(e.target.value)}
                required
                disabled={isWorking}
              />
              <button type="submit" className="btn btn-sm btn-primary" disabled={isWorking}>
                Spara
              </button>
              <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => setPasswordUserId(null)} disabled={isWorking}>
                Avbryt
              </button>
            </form>
          ) : (
            <div className="d-flex gap-2">
              <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => startEdit(user)} disabled={isWorking}>
                Ändra
              </button>
              <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => startSetPassword(user)} disabled={isWorking}>
                Sätt lösenord
              </button>
              {user.isActivated && (
                <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => handleRemovePassword(user)} disabled={isWorking}>
                  Ta bort lösenord
                </button>
              )}
              <button type="button" className="btn btn-sm btn-outline-danger" onClick={() => handleDelete(user)} disabled={isWorking}>
                Ta bort
              </button>
            </div>
          )}
        </td>
      </tr>
    );
  }

  void handleCreate;
  void currentUserId;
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
                onClick={() => alert("Panelen kommer i F4")}
                disabled={isWorking}>
                <UserRoundPlus size={16} />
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
                <table className="table table-sm w-auto align-middle mt-3">
                    <thead>
                        <tr>
                            <th>Namn</th>
                            <th>E-post</th>
                            <th>Kan logga in</th>
                            <th></th>
                        </tr>
                    </thead>
                    <tbody>
                        {visible.map((user) => user.id === editingId ? renderEditRow(user) : renderRow(user))}
                    </tbody>
                </table>
            )}
        </div>
    </div>
);


}

export default Users;
