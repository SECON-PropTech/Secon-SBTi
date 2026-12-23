import { useEffect, useMemo, useState } from "react";
import type { User, UserActionOutcome, UserDetails, UsersOutcome } from "../types/user";
import type { Permissions, Role } from "../types/role";
import { createUser, deleteUser, getUsers, removePassword, setPassword, updateUser } from "../Services/userService";
import { createRole, getRoles, setUserRoles } from "../Services/roleService";
import { definitionFor, emptyPermissions, permissionsFromRoles, roleNamesFor, 
  samePermissions } from "../utils/permissions";
import { Search, UserRoundPlus } from "lucide-react";
import { getCurrentUser } from "../Services/authService";
import "../components/Users/Users.css";
import UserCard from "../components/Users/UserCard";
import UserPanel from "../components/Users/UserPanel";
import ConfirmDialog from "../components/Users/ConfirmDialog";
import PasswordDialog from "../components/Users/PasswordDialog";
import Toast from "../components/Users/Toast";

//page for managing users

type ToastMessage = {
  title: string;
  description?: string;
};

function fullName(user: { firstName: string; lastName: string }): string {
  return user.firstName + " " + user.lastName;
}

function Users() {
  const [list, setList] = useState<UsersOutcome | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [toast, setToast] = useState<ToastMessage | null>(null);
  const [isWorking, setIsWorking] = useState(false);
  const [query, setQuery] = useState("");

  // used for the blue ring, so you can see which card is yours
  const [currentUserId, setCurrentUserId] = useState<string | null>(null);
  const [flashId, setFlashId] = useState<string | null>(null);

  // Only the id, so the panel follows the list when the user is changed from a dialog.
  const [panel, setPanel] = useState<{ userId: string | null } | null>(null);
  const [passwordUser, setPasswordUser] = useState<User | null>(null);
  const [confirm, setConfirm] = useState<{ kind: "delete" | "removePassword"; user: User } | null>(null);
  
  // Every role in the system, used to read the checkboxes out of each user's roleIds.
  const [roles, setRoles] = useState<Role[]>([]);

  // a panel can't be opened before the roles behind its boxes are known
  useEffect(() => {
    Promise.all([getUsers(), getRoles()]).then(([usersResult, rolesResult]) => {
      if (rolesResult.kind === "ok") {
        setRoles(rolesResult.data);
      } else {
        setMessage(rolesResult.message);
      }

      setList(usersResult);
    });

    getCurrentUser().then((user) => setCurrentUserId(user?.id ?? null));
  }, []);


  // Clears the green highlight
  useEffect(() => {
    if (flashId === null) {
      return;
    }

    const timer = window.setTimeout(() => setFlashId(null), 1600);

    return () => window.clearTimeout(timer);
  }, [flashId]);

  // Same pattern for the toast, which hides itself after a few seconds.
  useEffect(() => {
    if (toast === null) {
      return;
    }

    const timer = window.setTimeout(() => setToast(null), 4000);

    return () => window.clearTimeout(timer);
  }, [toast]);

  const users = useMemo(() => (list?.kind === "ok" ? list.data : []), [list]);

  const panelUser = panel === null || panel.userId === null
    ? null
    : users.find((user) => user.id === panel.userId) ?? null;

  const panelPermissions = useMemo(
    () => (panelUser === null ? emptyPermissions() : permissionsFromRoles(panelUser.roleIds, roles)),
    [panelUser, roles]
  );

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

  // Runs an action and reloads the list. Returns the reloaded users, or null if it failed
  async function run(action: () => Promise<UserActionOutcome>): Promise<User[] | null> {
    setIsWorking(true);
    setMessage(null);

    const result = await action();

    // Also after an error, since someone else may have changed the user
    const reloaded = await getUsers();
    setList(reloaded);
    setIsWorking(false);

    if (result.kind === "error") {
      setMessage(result.message);
      return null;
    }

    return reloaded.kind === "ok" ? reloaded.data : [];
  }

  function closePanel() {
    setPanel(null);
    setMessage(null);
  }

  // Makes sure every role in names exists, creating the ones that don't.
  // Returns their ids, or null and a message when something failed.
  // The list is fetched again because a role may have been created after the page loaded
  async function resolveRoleIds(names: string[]): Promise<string[] | null> {
    const current = await getRoles();

    if (current.kind === "error") {
      setMessage(current.message);
      return null;
    }

    let known = current.data;
    const ids: string[] = [];

    for (const name of names) {
      const existing = known.find((role) => role.name === name);

      if (existing !== undefined) {
        ids.push(existing.id);
        continue;
      }

      const definition = definitionFor(name);

      if (definition === undefined) {
        setMessage("Rollen " + name + " saknas och kunde inte skapas.");
        return null;
      }

      const created = await createRole(definition);

      if (created.kind === "error") {
        setMessage(created.message);
        return null;
      }

      known = [...known, created.role];
      ids.push(created.role.id);
    }

    setRoles(known);
    return ids;
  }

  // Saves the user first then their roles since a new user has no id until they exist.
  async function handleSaveUser(
    details: UserDetails,
    password: string | null,
    existing: User | null,
    permissions: Permissions,
  ) {
    setIsWorking(true);
    setMessage(null);

    let userId: string;

    if (existing === null) {
      const created = await createUser(details, password);

      if (created.kind === "error") {
        setList(await getUsers());
        setIsWorking(false);
        setMessage(created.message);
        return;
      }

      userId = created.id;
    } else {
      const updated = await updateUser(existing.id, details);

      if (updated.kind === "error") {
        setList(await getUsers());
        setIsWorking(false);
        setMessage(updated.message);
        return;
      }

      userId = existing.id;
    }

    let hasRoleError = false;

    // Untouched boxes are not sent, changing a name never replaces someones role
    if (!samePermissions(permissions, panelPermissions)) {
      const roleIds = await resolveRoleIds(roleNamesFor(permissions));

      if (roleIds === null) {
        hasRoleError = true;
      } else {
        const saved = await setUserRoles(userId, roleIds);

        if (saved.kind === "error") {
          setMessage(saved.message);
          hasRoleError = true;
        }
      }
    }

    setList(await getUsers());
    setIsWorking(false);

    if (hasRoleError) {
      setPanel({ userId });
      return;
    }

    setPanel(null);
    setFlashId(userId);

    if (existing === null) {
      setToast({
        title: fullName(details) + " skapad",
        description: password === null ? "Kan logga in när ett lösenord satts." : "Kan logga in direkt.",
      });
    }
  }


  async function handleSetPassword(user: User, password: string) {
    const saved = await run(() => setPassword(user.id, password));

    if (saved !== null) {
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
    const kind = confirm.kind;

    // Closed first, an error message is not hidden behind the dialog.
    setConfirm(null);

    if (kind === "delete") {
      const saved = await run(() => deleteUser(user.id));

      // The panel would be showing someone who no longer exists.
      if (saved !== null && panel?.userId === user.id) {
        setPanel(null);
      }

      return;
    }

    const saved = await run(() => removePassword(user.id));

    if (saved !== null) {
      setFlashId(user.id);
    }
  }

  // Without the list nothing on this page works, so only the reason is shown.
  if (list?.kind === "error") {
    return (
      <div className="users-page">
        <div className="users-header">
          <div>
            <h1 className="users-title">Användare</h1>
            <p className="users-subtitle">
              Hantera konton och användaruppgifter.
            </p>
          </div>
        </div>

        <div className="alert alert-danger">{list.message}</div>
      </div>
    );
  }

  return (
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
                onClick={() => setPanel({ userId: null })}
                disabled={isWorking}>
                <UserRoundPlus size={16}/>
                Ny användare
            </button>
        </div>

        {/* While the panel is open the message belongs inside it */}
        {message !== null && panel === null && (
            <div className="alert alert-danger">{message}</div>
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
                        onChange={(event) => setQuery(event.target.value)}/>
                </div>
            </div>

            {list === null && <p className="users-empty">Hämtar användare ..</p>}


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
                            permissions={permissionsFromRoles(user.roleIds, roles)}
                            isFlashing={user.id === flashId}
                            isWorking={isWorking}
                            onEdit={() => setPanel({ userId: user.id })}
                            onPassword={() => setPasswordUser(user)}
                            onRemovePassword={() => setConfirm({ kind: "removePassword", user })}
                            onDelete={() => setConfirm({ kind: "delete", user })}/>
                    ))}
                </div>
            )}
        </div>

        {panel !== null && (
            <UserPanel
                user={panelUser}
                users={users}
                isMe={panelUser !== null && panelUser.id === currentUserId}
                initialPermissions={panelPermissions}
                isWorking={isWorking}
                error={message}
                onClose={closePanel}
                onSave={handleSaveUser}
                onPassword={setPasswordUser}
                onRemovePassword={(user) => setConfirm({ kind: "removePassword", user })}
                onDelete={(user) => setConfirm({ kind: "delete", user })}
            />
        )}

        {passwordUser !== null && (
            <PasswordDialog
                user={passwordUser}
                isWorking={isWorking}
                onClose={() => setPasswordUser(null)}
                onSave={handleSetPassword}
            />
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

        {toast !== null && (
            <Toast title={toast.title} description={toast.description} onClose={() => setToast(null)}/>
        )}
    </div>
  );
}

export default Users;

