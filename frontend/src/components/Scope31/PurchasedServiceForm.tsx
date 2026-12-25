import { Check, ChevronRight, X } from "lucide-react";
import { useEffect, useRef, useState, type FormEvent, type KeyboardEvent } from "react";
import { createPurchasedService, updatePurchasedService, type CreatePurchasedServiceRequest, type PurchasedServiceResponse } from "../../Services/purchasedServicesService";

import { getServiceAccounts } from "../../Services/serviceAccountService";
import type { ServiceAccountMapping, ServiceAccountsOutcome } from "../../types/serviceAccounts";

type Props = {
    year: string;
    service?: PurchasedServiceResponse;
    onCancel: () => void;
    onSaved: (service: PurchasedServiceResponse) => void;
}

/**this registers a service purchase in SEK for the selected reporting year */
export default function PurchasedServiceForm({ year, service, onCancel, onSaved }: Props) {
    const [quality, setQuality] = useState(service?.measurementQuality ?? "measured");
    const [error, setError] = useState("");
    const [isSaving, setIsSaving] = useState(false);
    const saving = useRef(false);

    const [accountsResult, setAccountsResult] =
        useState<ServiceAccountsOutcome<ServiceAccountMapping[]> | null>(null);
    const isCreating = !service;

    // Load configured services when the new row opens.
    useEffect(() => {
        if (!isCreating) return;

        let active = true;
        void getServiceAccounts()
            .then((result) => {
                if (active) setAccountsResult(result);
            })
            .catch(() => {
                if (active) setAccountsResult({ kind: "error", message: "Kunde inte hämta tjänster." });
            });

        return () => { active = false; };
    }, [isCreating]);


    const initialFields = {
        periodFrom: service?.periodFrom ?? "",
        periodTo: service?.periodTo ?? "",
        accountNo: service?.accountNo ?? "",
        amount: service ? String(service.value) : "",
        comment: service?.comment ?? "",
    };
    const [fields, setFields] = useState(initialFields);

    const accounts = accountsResult?.kind === "ok" ? accountsResult.data : [];
    const selectedAccount = accounts.find((account) => account.accountNo === fields.accountNo);
    const canChooseService = accounts.length > 0;
    const serviceOptionLabel = (account: ServiceAccountMapping) =>
        account.serviceLabel?.trim() || account.serviceCategoryName;
    const labelCounts = new Map<string, number>();
    for (const account of accounts) {
        const label = serviceOptionLabel(account);
        labelCounts.set(label, (labelCounts.get(label) ?? 0) + 1);
    }


    function change(field: keyof typeof fields, value: string) {
        setFields((current) => ({ ...current, [field]: value }));
        setError("");
    }

    function fieldClass(value: string, extra = "") {
        return ["scope31__row-field", extra, !value.trim() && "scope31__row-field-missing"]
            .filter(Boolean).join(" ");
    }

    const isDirty = !service || quality !== service.measurementQuality ||
        Object.entries(fields).some(([field, value]) => value !== initialFields[field as keyof typeof fields]);
    const canSave = isDirty && (Boolean(service) || Boolean(selectedAccount)) && [fields.periodFrom, fields.periodTo, fields.accountNo, fields.amount]
        .every((value) => value.trim().length > 0);

    function handleRowKey(event: KeyboardEvent<HTMLTableRowElement>) {
        if (event.key === "Escape" && !saving.current && !event.nativeEvent.isComposing) {
            event.preventDefault();
            onCancel();
            return;
        }

        if (event.key === "Enter" && event.target instanceof HTMLInputElement &&
            !event.nativeEvent.isComposing && !saving.current) {
            event.preventDefault();
            if (canSave) event.target.form?.requestSubmit();
        }
    }

    const firstDay = `${year}-01-01`;
    const lastDay = `${year}-12-31`;

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        if (saving.current || !canSave) return;

        const fields = new FormData(event.currentTarget);
        const accountNo = selectedAccount?.accountNo ?? service?.accountNo ?? "";
        const amount = String(fields.get("amount") ?? "").trim().replace(",", ".");
        const value = Number(amount);

        if (!accountNo) {
            setError("Välj en tjänst.");
            return;
        }

        //acept Swedish decimal commas without treating a blank amount as zero.
        if (!/^\d+(?:\.\d{1,2})?$/.test(amount) || !Number.isFinite(value)) {
            setError("Ange ett belopp i SEK med högst två decimaler.");
            return;
        }

        saving.current = true;
        setIsSaving(true);
        setError("");

        let savedService: PurchasedServiceResponse;
        try {
            const changes: Omit<CreatePurchasedServiceRequest, "accountNo"> = {
                periodFrom: String(fields.get("periodFrom") ?? ""),
                periodTo: String(fields.get("periodTo") ?? ""),
                value,
                unit: "sek",
                measurementQuality: fields.get("measurementQuality") === "estimated"
                    ? "estimated"
                    : "measured",
                comment: String(fields.get("comment") ?? "").trim(),
            };

            //uses the original account to identify an existing service.
            if (service) {
                savedService = await updatePurchasedService(service, changes);
            } else {
                savedService = await createPurchasedService({ ...changes, accountNo });
            }
        } catch (cause) {
            setError(cause instanceof Error ? cause.message : "Kunde inte spara tjänsten.");
            return;
        } finally {
            saving.current = false;
            setIsSaving(false);
        }

        onSaved(savedService);
    }

    const formId = "scope31-service-editor";

    return (
        <>
            <tr className="scope31__purchase-row scope31__row-open scope31__row-editing" onKeyDown={handleRowKey}>
                <td className="scope31__chevron-cell">
                    <button type="button" className="btn btn-sm border-0 scope31__edit-button"
                        disabled aria-expanded="true" aria-label="Detaljer visas under redigering">
                        <ChevronRight size={18} className="scope31__chevron" aria-hidden="true" />
                    </button>
                </td>
                <td>
                    <input form={formId} name="periodFrom" type="date"
                        className={fieldClass(fields.periodFrom)} aria-label="Från och med"
                        min={firstDay} max={lastDay} value={fields.periodFrom} onChange={(event) => change("periodFrom", event.target.value)}
                        disabled={isSaving} required />
                </td>
                <td>
                    <input form={formId} name="periodTo" type="date"
                        className={fieldClass(fields.periodTo)} aria-label="Till och med"
                        min={firstDay} max={lastDay} value={fields.periodTo} onChange={(event) => change("periodTo", event.target.value)}
                        disabled={isSaving} required />
                </td>
                <td>
                    {service ? (
                        service.serviceCategoryName?.trim() || "Saknar tjänstekategori"
                    ) : (
                        <select
                            className={fieldClass(fields.accountNo)}
                            aria-label="Välj tjänst"
                            value={fields.accountNo}
                            onChange={(event) => change("accountNo", event.target.value)}
                            disabled={isSaving || !canChooseService}
                        >
                            <option value="">
                                {accountsResult === null ? "Hämtar tjänster…" : "Välj tjänst"}
                            </option>
                            {accounts.map((account) => {
                                const label = serviceOptionLabel(account);
                                return (
                                    <option key={account.accountNo} value={account.accountNo}>
                                        {(labelCounts.get(label) ?? 0) > 1
                                            ? label + " (" + account.accountNo + ")"
                                            : label}
                                    </option>
                                );
                            })}
                        </select>
                    )}
                </td>
                <td>
                    {fields.accountNo || "–"}
                </td>
                <td className="text-end">
                    <input form={formId} name="amount" inputMode="decimal"
                        className={fieldClass(fields.amount, "scope31__row-field-amount")}
                        aria-label="Belopp (SEK)" placeholder="Saknas"
                        value={fields.amount} onChange={(event) => change("amount", event.target.value)} disabled={isSaving} required />
                </td>
                <td className="text-end scope31__actions-cell">
                    {/* Inputs in other cells use the form attribute to submit together. */}
                    <form id={formId} onSubmit={handleSubmit}
                        className="d-flex justify-content-end align-items-center gap-2">
                        <button type="submit" className="btn btn-sm scope31__primary"
                            disabled={isSaving || !canSave}>
                            <Check size={14} aria-hidden="true" /> {isSaving ? "Sparar…" : "Spara"}
                        </button>
                        <button type="button" className="btn btn-sm border-0 scope31__edit-button"
                            aria-label="Avbryt" disabled={isSaving} onClick={onCancel}>
                            <X size={16} aria-hidden="true" />
                        </button>
                    </form>
                </td>
            </tr>
            <tr className="scope31__details-row scope31__row-editing" onKeyDown={handleRowKey}>
                <td />
                <td colSpan={6}>
                    <div className="scope31__details-grid">
                        <dl className="scope31__details">
                            <div>
                                <dt>Datakvalitet</dt>
                                <dd>
                                    <input form={formId} type="hidden" name="measurementQuality" value={quality} />
                                    <div className="scope31__quality-switch" role="group" aria-label="Datakvalitet">
                                        <button type="button" disabled={isSaving}
                                            aria-pressed={quality === "measured"}
                                            className={quality === "measured"
                                                ? "scope31__pill scope31__pill-green"
                                                : "scope31__pill scope31__pill-off"}
                                            onClick={() => setQuality("measured")}>
                                            Verifierad
                                        </button>
                                        <button type="button" disabled={isSaving}
                                            aria-pressed={quality === "estimated"}
                                            className={quality === "estimated"
                                                ? "scope31__pill"
                                                : "scope31__pill scope31__pill-off"}
                                            onClick={() => setQuality("estimated")}>
                                            Uppskattad
                                        </button>
                                    </div>
                                </dd>
                            </div>
                            <div className="scope31__details-comment">
                                <dt><label htmlFor="service-row-comment">Kommentar</label></dt>
                                <dd>
                                    <input id="service-row-comment" form={formId} name="comment"
                                        className="scope31__row-field scope31__row-field-wide"
                                        placeholder="Valfritt" maxLength={2000}
                                        value={fields.comment} onChange={(event) => change("comment", event.target.value)} disabled={isSaving} />
                                </dd>
                            </div>
                        </dl>
                        <dl className="scope31__details">
                            <div>
                                <dt>Tjänstekategori</dt>
                                <dd>{service?.serviceCategoryName ?? selectedAccount?.serviceCategoryName ?? "–"}</dd>
                            </div>
                        </dl>
                    </div>
                    {isCreating && accountsResult?.kind === "error" && (
                        <p className="alert alert-danger mt-2 mb-0" role="alert">{accountsResult.message}</p>
                    )}
                    {isCreating && accountsResult?.kind === "ok" && !canChooseService && (
                        <p className="text-secondary mt-2 mb-0">Inga tjänster är kopplade till konton ännu.</p>
                    )}
                    {error && <p className="alert alert-danger mt-2 mb-0" role="alert">{error}</p>}
                </td>
            </tr>
        </>
    );
}


