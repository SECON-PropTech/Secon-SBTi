import { TriangleAlert } from "lucide-react";

import Tooltip from "../Scope311/Tooltip";

type Props = {
    label: string;
};

// Shown instead of an empty cell, so a gap is visible rather than silent.
function MissingIcon({ label }: Props) {
    return (
        <Tooltip text={label}>
            <TriangleAlert size={16} className="scope31__warning-icon" aria-label={label} />
        </Tooltip>
    );
}

export default MissingIcon;
