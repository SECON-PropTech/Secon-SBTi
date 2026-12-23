import { UserRoundPen } from "lucide-react";
import type { User } from "../../types/user";
import type { Permissions } from "../../types/role";
import PermissionBadges from "./PermissionBadges";
import Initials from "./Initials";
import StatusText from "./StatusText";
import UserCardMenu from "./UserCardMenu";

type Props = {
    user: User;
    isMe: boolean;
    permissions: Permissions;
    isFlashing: boolean;
    isWorking: boolean;
    onEdit: () => void;
    onPassword: () => void;
    onRemovePassword: () => void;
    onDelete: () => void;
};

// One user as a card in the grid.
function UserCard({ user, isMe, permissions, isFlashing, isWorking, onEdit, 
    onPassword, onRemovePassword, onDelete }: Props) {
    return (
        <div className={isFlashing ? "users-card users-card-flash" : "users-card"}>
            <div className="users-card-actions">
                <span className="users-tooltip" data-tooltip="Ändra uppgifter">
                    <button
                        type="button"
                        className="users-icon-button"
                        aria-label={"Ändra uppgifter för " + user.firstName + " " + user.lastName}
                        onClick={onEdit}
                        disabled={isWorking}>

                        <UserRoundPen size={16}/>
                    </button>
                </span>

                <UserCardMenu
                    user={user}
                    isMe={isMe}
                    isWorking={isWorking}
                    onEdit={onEdit}
                    onPassword={onPassword}
                    onRemovePassword={onRemovePassword}
                    onDelete={onDelete}/>
            </div>

            <Initials firstName={user.firstName} lastName={user.lastName} size="lg" isMe={isMe}/>

            <div className="users-card-name">
                <p className="users-card-fullname">{user.firstName} {user.lastName}</p>
            </div>

            
            <p className="users-card-email">{user.email ?? "Ingen e-post"}</p>

            <div className="users-card-status">
                <StatusText isActivated={user.isActivated}/>
            </div>
            
            <div className="users-card-badges">
                <PermissionBadges permissions={permissions}/>
            </div>

        </div>
    );
}

export default UserCard;


