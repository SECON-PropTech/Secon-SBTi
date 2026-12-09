import { useEffect, useState, type FormEvent } from "react";
import type { User, UserActionOutcome, UserDetails, UsersOutcome } from "../types/user";
import { createUser, deleteUser, getUsers, removePassword, setPassword, updateUser } from "../Services/userService";

// A plain, functional page for managing users. The frontend team makes the real one.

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
  }, []);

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

  return (
    <div className="p-4">
      <h1 className="fs-2">Användare</h1>

      {message !== null && (
        <div className={message.kind === "success" ? "alert alert-success" : "alert alert-danger"}>
          {message.text}
        </div>
      )}

      <h2 className="fs-4 mt-4">Ny användare</h2>

      <form onSubmit={handleCreate} className="mb-5" style={{ maxWidth: 400 }}>
        <div className="mb-2">
          <label htmlFor="new-first-name" className="form-label">Förnamn</label>
          <input
            id="new-first-name"
            className="form-control"
            value={newDetails.firstName}
            onChange={(e) => setNewDetails({ ...newDetails, firstName: e.target.value })}
            required
            disabled={isWorking}
          />
        </div>

        <div className="mb-2">
          <label htmlFor="new-last-name" className="form-label">Efternamn</label>
          <input
            id="new-last-name"
            className="form-control"
            value={newDetails.lastName}
            onChange={(e) => setNewDetails({ ...newDetails, lastName: e.target.value })}
            required
            disabled={isWorking}
          />
        </div>

        <div className="mb-2">
          <label htmlFor="new-email" className="form-label">E-post</label>
          <input
            id="new-email"
            type="email"
            className="form-control"
            value={newDetails.email}
            onChange={(e) => setNewDetails({ ...newDetails, email: e.target.value })}
            required
            disabled={isWorking}
          />
        </div>

        <div className="mb-3">
          <label htmlFor="new-password" className="form-label">Lösenord</label>
          <input
            id="new-password"
            type="password"
            autoComplete="new-password"
            className="form-control"
            value={newPassword}
            onChange={(e) => setNewPassword(e.target.value)}
            disabled={isWorking}
          />
          <div className="form-text">
            Lämnas fältet tomt kan användaren inte logga in förrän ett lösenord har satts.
          </div>
        </div>

        <button type="submit" className="btn btn-primary" disabled={isWorking}>
          Skapa användare
        </button>
      </form>

      <h2 className="fs-4">Alla användare</h2>

      {list === null && <p>Hämtar användare ..</p>}

      {list?.kind === "error" && <div className="alert alert-danger">{list.message}</div>}

      {list?.kind === "ok" && list.data.length === 0 && <p>Inga användare ännu.</p>}

      {list?.kind === "ok" && list.data.length > 0 && (
        <table className="table table-sm w-auto align-middle">
          <thead>
            <tr>
              <th>Namn</th>
              <th>E-post</th>
              <th>Kan logga in</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {list.data.map((user) => user.id === editingId ? renderEditRow(user) : renderRow(user))}
          </tbody>
        </table>
      )}
    </div>
  );
}

export default Users;
