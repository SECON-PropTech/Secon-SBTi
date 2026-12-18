import { useEffect, useState } from "react";
import type { FormEvent } from "react";
import type {
    ServiceAccountDraft,
    ServiceAccountMapping,
    ServiceAccountsOutcome,
    ServiceCategory,
} from "../types/serviceAccounts";
import {
    addDefaultServiceAccounts,
    createServiceAccount,
    deleteServiceAccount,
    getServiceAccounts,
    getServiceCategories,
    updateServiceAccount,
} from "../Services/serviceAccountService";

// Page for choosing which Visma accounts count as purchased services (scope 3.1),
// and which service category each of them is reported in.

type PageData =
    | { kind: "ok"; categories: ServiceCategory[]; accounts: ServiceAccountMapping[] }
    | { kind: "error"; message: string };

// The fields of the add form and of the row being edited, as typed.
type AccountForm = {
    accountNo: string;
    serviceCategoryId: string;
    serviceLabel: string;
};

const emptyForm: AccountForm = { accountNo: "", serviceCategoryId: "", serviceLabel: "" };

async function loadPage(): Promise<PageData> {
    const [categories, accounts] = await Promise.all([getServiceCategories(), getServiceAccounts()]);

    if (categories.kind === "error") {
        return categories;
    }

    if (accounts.kind === "error") {
        return accounts;
    }

    return { kind: "ok", categories: categories.data, accounts: accounts.data };
}

function toDraft(form: AccountForm): ServiceAccountDraft {
    return {
        serviceCategoryId: form.serviceCategoryId,
        serviceLabel: form.serviceLabel.trim() === "" ? null : form.serviceLabel.trim(),
    };
}

type CategorySelectProps = {
    id: string;
    value: string;
    categories: ServiceCategory[];
    disabled: boolean;
    onChange: (categoryId: string) => void;
};

function CategorySelect({ id, value, categories, disabled, onChange }: CategorySelectProps) {
    return (
        <select
            id={id}
            className="form-select"
            value={value}
            disabled={disabled}
            required
            onChange={(event) => onChange(event.target.value)}>
            <option value="">Välj kategori</option>
            {categories.map((category) => (
                <option key={category.id} value={category.id}>{category.name}</option>
            ))}
        </select>
    );
}

function ServiceAccounts() {
    const [page, setPage] = useState<PageData | null>(null);
    const [newAccount, setNewAccount] = useState<AccountForm>(emptyForm);
    const [editing, setEditing] = useState<AccountForm | null>(null);
    const [deleting, setDeleting] = useState<ServiceAccountMapping | null>(null);
    const [isWorking, setIsWorking] = useState(false);
    const [notice, setNotice] = useState<string | null>(null);
    const [error, setError] = useState<string | null>(null);

    useEffect(() => {
        loadPage().then(setPage);
    }, []);

    // Sends a change, then reloads the page so the list shows what is saved. True if the change was saved.
    async function save<T>(
        request: () => Promise<ServiceAccountsOutcome<T>>,
        successText: (data: T) => string
    ): Promise<boolean> {
        setIsWorking(true);
        setNotice(null);
        setError(null);

        const result = await request();

        if (result.kind === "ok") {
            setNotice(successText(result.data));
            setPage(await loadPage());
        } else {
            setError(result.message);
        }

        setIsWorking(false);

        return result.kind === "ok";
    }

    async function handleAdd(event: FormEvent) {
        event.preventDefault();

        const accountNo = newAccount.accountNo.trim();
        const saved = await save(
            () => createServiceAccount(accountNo, toDraft(newAccount)),
            () => `Konto ${accountNo} lades till.`);

        if (saved) {
            setNewAccount(emptyForm);
        }
    }

    async function handleSaveEdit(form: AccountForm) {
        const saved = await save(
            () => updateServiceAccount(form.accountNo, toDraft(form)),
            () => `Konto ${form.accountNo} sparades.`);

        if (saved) {
            setEditing(null);
        }
    }

    async function handleDelete(account: ServiceAccountMapping) {
        await save(
            () => deleteServiceAccount(account.accountNo),
            () => `Konto ${account.accountNo} togs bort.`);

        setDeleting(null);
    }

    function handleAddDefaults() {
        save(
            addDefaultServiceAccounts,
            (result) => `${result.categoriesAdded} tjänstekategorier och ${result.accountsAdded} konton lades till.`);
    }

    if (page === null) {
        return <p>Laddar ...</p>;
    }

    if (page.kind === "error") {
        return (
            <div>
                <h1 className="fs-2 mb-4">Tjänstekonton</h1>
                <div className="alert alert-danger" role="alert">{page.message}</div>
            </div>
        );
    }

    const { categories, accounts } = page;

    return (
        <div>
            <div className="mb-4">
                <h1 className="fs-2 my-1">Tjänstekonton</h1>
                <p className="mb-0">
                    Konton i Visma som räknas som köpta tjänster (scope 3.1), och vilken tjänstekategori de rapporteras i.
                </p>
            </div>

            {notice !== null && <div className="alert alert-success" role="status">{notice}</div>}
            {error !== null && <div className="alert alert-danger" role="alert">{error}</div>}

            {accounts.length === 0 && (
                <div className="alert alert-info">
                    <p>
                        Inga konton är kopplade ännu. Standardlistan innehåller de 26 tjänstekategorierna och de konton
                        som Secon rapporterade som köpta tjänster för 2025. Du kan ändra listan efteråt.
                    </p>
                    <button type="button" className="btn btn-primary" onClick={handleAddDefaults} disabled={isWorking}>
                        Lägg till standardlistan (2025)
                    </button>
                </div>
            )}

            <h2 className="fs-5">Lägg till konto</h2>

            {categories.length === 0 ? (
                <p className="text-secondary">Lägg till standardlistan först, så finns tjänstekategorierna att välja bland.</p>
            ) : (
                <form className="row g-2 align-items-end mb-4" onSubmit={handleAdd}>
                    <div className="col-auto">
                        <label className="form-label" htmlFor="new-account-no">Konto</label>
                        <input
                            id="new-account-no"
                            className="form-control"
                            inputMode="numeric"
                            maxLength={4}
                            placeholder="t.ex. 6540"
                            required
                            value={newAccount.accountNo}
                            disabled={isWorking}
                            onChange={(event) => setNewAccount({ ...newAccount, accountNo: event.target.value })}/>
                    </div>

                    <div className="col-auto">
                        <label className="form-label" htmlFor="new-account-category">Tjänstekategori</label>
                        <CategorySelect
                            id="new-account-category"
                            value={newAccount.serviceCategoryId}
                            categories={categories}
                            disabled={isWorking}
                            onChange={(categoryId) => setNewAccount({ ...newAccount, serviceCategoryId: categoryId })}/>
                    </div>

                    <div className="col-auto">
                        <label className="form-label" htmlFor="new-account-label">Benämning (valfri)</label>
                        <input
                            id="new-account-label"
                            className="form-control"
                            maxLength={100}
                            placeholder="t.ex. Lokalhyra"
                            value={newAccount.serviceLabel}
                            disabled={isWorking}
                            onChange={(event) => setNewAccount({ ...newAccount, serviceLabel: event.target.value })}/>
                    </div>

                    <div className="col-auto">
                        <button type="submit" className="btn btn-primary" disabled={isWorking}>Lägg till</button>
                    </div>
                </form>
            )}

            {accounts.length > 0 && (
                <table className="table align-middle">
                    <thead>
                        <tr>
                            <th>Konto</th>
                            <th>Benämning</th>
                            <th>Tjänstekategori</th>
                            <th><span className="visually-hidden">Åtgärder</span></th>
                        </tr>
                    </thead>

                    <tbody>
                        {accounts.map((account) => editing?.accountNo === account.accountNo ? (
                            <tr key={account.accountNo}>
                                <td>{account.accountNo}</td>
                                <td>
                                    <input
                                        className="form-control"
                                        aria-label="Benämning"
                                        maxLength={100}
                                        value={editing.serviceLabel}
                                        disabled={isWorking}
                                        onChange={(event) => setEditing({ ...editing, serviceLabel: event.target.value })}/>
                                </td>
                                <td>
                                    <CategorySelect
                                        id={`edit-category-${account.accountNo}`}
                                        value={editing.serviceCategoryId}
                                        categories={categories}
                                        disabled={isWorking}
                                        onChange={(categoryId) => setEditing({ ...editing, serviceCategoryId: categoryId })}/>

                                    {/* The category is looked up when purchased services are read, so earlier data moves too. */}
                                    {editing.serviceCategoryId !== account.serviceCategoryId && (
                                        <div className="form-text">
                                            Kontots köpta tjänster flyttas också till den nya kategorin, även för tidigare år.
                                        </div>
                                    )}
                                </td>
                                <td className="text-end text-nowrap">
                                    <button
                                        type="button"
                                        className="btn btn-primary btn-sm me-2"
                                        onClick={() => handleSaveEdit(editing)}
                                        disabled={isWorking || editing.serviceCategoryId === ""}>
                                        Spara
                                    </button>
                                    <button
                                        type="button"
                                        className="btn btn-outline-secondary btn-sm"
                                        onClick={() => setEditing(null)}
                                        disabled={isWorking}>
                                        Avbryt
                                    </button>
                                </td>
                            </tr>
                        ) : (
                            <tr key={account.accountNo}>
                                <td>{account.accountNo}</td>
                                <td>{account.serviceLabel ?? ""}</td>
                                <td>{account.serviceCategoryName}</td>
                                <td className="text-end text-nowrap">
                                    <button
                                        type="button"
                                        className="btn btn-outline-secondary btn-sm me-2"
                                        disabled={isWorking}
                                        onClick={() => {
                                            setNotice(null);
                                            setError(null);
                                            setEditing({
                                                accountNo: account.accountNo,
                                                serviceCategoryId: account.serviceCategoryId,
                                                serviceLabel: account.serviceLabel ?? "",
                                            });
                                        }}>
                                        Ändra
                                    </button>
                                    <button
                                        type="button"
                                        className="btn btn-outline-danger btn-sm"
                                        disabled={isWorking}
                                        onClick={() => setDeleting(account)}>
                                        Ta bort
                                    </button>
                                </td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            )}

            {deleting !== null && (
                <>
                    <div className="modal d-block" role="dialog" aria-modal="true" aria-labelledby="delete-account-title">
                        <div className="modal-dialog modal-dialog-centered">
                            <div className="modal-content">
                                <div className="modal-header">
                                    <h2 className="modal-title fs-5" id="delete-account-title">
                                        Ta bort konto {deleting.accountNo}?
                                    </h2>
                                </div>

                                <div className="modal-body">
                                    <p className="mb-0">
                                        Kontot räknas inte längre som köpt tjänst. Du kan lägga till det igen senare.
                                    </p>
                                </div>

                                <div className="modal-footer">
                                    <button
                                        type="button"
                                        className="btn btn-outline-secondary"
                                        onClick={() => setDeleting(null)}
                                        disabled={isWorking}>
                                        Avbryt
                                    </button>
                                    <button
                                        type="button"
                                        className="btn btn-danger"
                                        onClick={() => handleDelete(deleting)}
                                        disabled={isWorking}>
                                        {isWorking ? "Tar bort ..." : "Ta bort"}
                                    </button>
                                </div>
                            </div>
                        </div>
                    </div>
                    <div className="modal-backdrop show"/>
                </>
            )}
        </div>
    );
}

export default ServiceAccounts;
