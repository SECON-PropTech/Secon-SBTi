type Props = {
    isActivated: boolean;
};

// Green dot and when the user has a password, grey dot when not
// isActivated comes from the backend and is simply PasswordHash != null.
function StatusText({ isActivated }: Props) {
    return (
        <span className={isActivated ? "users-status users-status-active" : "users-status"}>
            <span className="users-status-dot"/>
            {isActivated ? "Aktiv" : "Saknar lösenord"}
        </span>
    );
}

export default StatusText;
