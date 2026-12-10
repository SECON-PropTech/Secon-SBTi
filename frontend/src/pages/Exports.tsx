import type { PageId } from "../types/navigation";

type Props = {
    onSelect: (page: PageId) => void;
};

/** Hub that opens the page for each export. */
function Exports({ onSelect }: Props) {
    return (
        <div>
            <h1>Exporter</h1>

            <button type="button" className="btn btn-primary me-2" onClick={() => onSelect("atmoz-export")}>3.1 Köpta varor</button>
            <button type="button" className="btn btn-primary me-2" disabled>3.1 Köpta tjänster</button>
            <button type="button" className="btn btn-primary me-2" disabled>3.11 Användning av sålda produkter</button>
            <button type="button" className="btn btn-primary" disabled>3.12 Slutbehandling av sålda produkter</button>
        </div>
    );
}

export default Exports;
