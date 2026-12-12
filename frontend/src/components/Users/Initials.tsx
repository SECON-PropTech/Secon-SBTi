type Props = {
    firstName: string;
    lastName: string;
    size?: "md" | "lg";
    isMe?: boolean;
};

// The round marker with the users initials. a blue ring means it is you
function Initials({ firstName, lastName, size = "md", isMe = false }: Props) {
    // charAt gives an empty string if the name is empty
    const letters = (firstName.charAt(0) + lastName.charAt(0)).toUpperCase();

    const classNames = ["users-initials"];
    if (size === "lg") { classNames.push("users-initials-lg"); }
    if (isMe) { classNames.push("users-initials-me"); }

    return (
        <span
            className={classNames.join(" ")}
            // The ring is only a colour so it says nothing to a screen reader on its own.
            title={isMe ? "Det här är du" : undefined}
            aria-label={isMe ? "Det här är du" : undefined}>
            {letters}
        </span>
    );
}

export default Initials;
