import { Fragment } from "react";
import { Check, ChevronRight, Pencil } from "lucide-react";
import { serviceRowId, type PurchasedServiceResponse } from "../../Services/purchasedServicesService";
import { formatDate, formatNumber } from "../../utils/format";
import PurchasedServiceForm from "./PurchasedServiceForm";

type Props = {
    year: string;
    services: PurchasedServiceResponse[];
    editor: "new" | PurchasedServiceResponse | null;
    editingDisabled: boolean;
    canEdit: boolean;
    expandedIds: ReadonlySet<string>;
    onToggleDetails: (id: string) => void;
    onEdit: (service: PurchasedServiceResponse) => void;
    onCancel: () => void;
    onSaved: (service: PurchasedServiceResponse) => void;
    savedId: string | null;
};

/** Inserts the new service above saved rows and edits existing services in place. */
export default function PurchasedServicesTable({
    year, services, editor, editingDisabled, canEdit, expandedIds, onToggleDetails, onEdit, onCancel, onSaved, savedId,
}: Props) {
    return (
        <div className="table-responsive scope31__table-scroll"
            role="region" aria-label="Registrerade tjänster" tabIndex={0}>
            <table className="table align-middle mb-0">
                <thead className="scope31__table-header">
                    <tr>
                        <th scope="col" className="scope31__chevron-cell">
                            <span className="visually-hidden">Detaljer</span>
                        </th>
                        <th scope="col">Från och med</th>
                        <th scope="col">Till och med</th>
                        <th scope="col">Tjänstekategori</th>
                        <th scope="col">Konto</th>
                        <th scope="col" className="text-end">Belopp</th>
                        <th scope="col" className="text-end scope31__actions-cell">Åtgärder</th>
                    </tr>
                </thead>
                <tbody>
                    {editor === "new" && (
                        <PurchasedServiceForm key="new" year={year}
                            onCancel={onCancel} onSaved={onSaved} />
                    )}
                    {services.map((service) => {
                        const key = serviceRowId(service);
                        const isEditing = editor !== null && editor !== "new" &&
                            editor.reportId === service.reportId && editor.accountNo === service.accountNo;

                        if (isEditing) {
                            return <PurchasedServiceForm key={key} year={year} service={service}
                                onCancel={onCancel} onSaved={onSaved} />;
                        }

                        const measured = service.measurementQuality === "measured";

                        return (
                            <Fragment key={key}>
                            <tr id={key} className={[
                                "scope31__purchase-row",
                                expandedIds.has(key) && "scope31__row-open",
                                savedId === key && "scope31__row-saved",
                            ].filter(Boolean).join(" ")}
                                onClick={editingDisabled ? undefined : (event) => {
                                    if (!(event.target instanceof Element && event.target.closest("button"))) {
                                        onToggleDetails(key);
                                    }
                                }}>
                                <td className="scope31__chevron-cell">
                                    <button type="button" className="btn btn-sm border-0 scope31__edit-button"
                                        disabled={editingDisabled}
                                        aria-label={expandedIds.has(key) ? "Dölj tjänstedetaljer" : "Visa tjänstedetaljer"}
                                        aria-expanded={expandedIds.has(key)}
                                        onClick={() => onToggleDetails(key)}>
                                        <ChevronRight size={18} className="scope31__chevron" aria-hidden="true" />
                                    </button>
                                </td>
                                <td className="text-nowrap">{formatDate(service.periodFrom)}</td>
                                <td className="text-nowrap">{formatDate(service.periodTo)}</td>
                                <td>
                                    {service.serviceCategoryName?.trim() || (
                                        <span className="text-secondary">Saknar tjänstekategori</span>
                                    )}
                                </td>
                                <td>{service.accountNo}</td>
                                <td className="text-end text-nowrap scope31__amount">
                                    {formatNumber(service.value)} SEK
                                </td>
                                <td className="text-end scope31__actions-cell">
                                    <button type="button" className="btn btn-sm border-0 scope31__edit-button"
                                        aria-label={`Redigera tjänst för konto ${service.accountNo}`}
                                        disabled={!canEdit || editingDisabled} onClick={() => onEdit(service)}>
                                        <Pencil size={16} aria-hidden="true" />
                                    </button>
                                </td>
                            </tr>
                            {expandedIds.has(key) && (
                                <tr className="scope31__details-row">
                                    <td />
                                    <td colSpan={6}>
                                        <div className="scope31__details-grid">
                                            <dl className="scope31__details">
                                                <div>
                                                    <dt>Datakvalitet</dt>
                                                    <dd>
                                                        <span className={measured ? "scope31__pill scope31__pill-green" : "scope31__pill"}>
                                                            {measured ? <Check size={12} aria-hidden="true" /> : <span aria-hidden="true">≈</span>}
                                                            {measured ? "Verifierad" : "Uppskattad"}
                                                        </span>
                                                    </dd>
                                                </div>
                                                <div className="scope31__details-comment">
                                                    <dt>Kommentar</dt>
                                                    <dd>{service.comment || <span className="text-secondary fst-italic">Ingen kommentar</span>}</dd>
                                                </div>
                                            </dl>
                                            <dl className="scope31__details">
                                                <div>
                                                    <dt>Tjänstekategori</dt>
                                                    <dd>{service.serviceCategoryName ?? "Saknar tjänstekategori"}</dd>
                                                </div>
                                            </dl>
                                        </div>
                                    </td>
                                </tr>
                            )}
                            </Fragment>
                        );
                    })}
                </tbody>
            </table>
        </div>
    );
}

