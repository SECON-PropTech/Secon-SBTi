import { useEffect, useRef, useState } from "react";
import { getAtmozScope312Export } from "../../Services/atmozScope312ExportService";
import type {
    AtmozScope312ExportResponse,
} from "../../types/atmozScope312Export";
import {
    copyTextToClipboard,
    guessDecimalSeparator,
    type DecimalSeparator,
} from "../../utils/excelClipboard";
import { toAtmozScope312Tsv } from "../../utils/atmozScope312Clipboard";

type Props = {
    year: number;
};

const ATMOZ_TAB = "3.12 Slutbehandling sålda prod.";

function formatWeight(value: number): string {
    return value.toLocaleString("sv-SE", {
        maximumFractionDigits: 6,
    });
}

export default function AtmozScope312ExportPanel({ year }: Props) {
    const dialogRef = useRef<HTMLDialogElement>(null);
    const requestRef = useRef<AbortController | null>(null);

    const [data, setData] =
        useState<AtmozScope312ExportResponse | null>(null);
    const [loadError, setLoadError] = useState("");
    const [copyMessage, setCopyMessage] = useState("");
    const [copyError, setCopyError] = useState("");
    const [decimalSeparator, setDecimalSeparator] =
        useState<DecimalSeparator>(guessDecimalSeparator);

    useEffect(() => {
        return () => {
            requestRef.current?.abort();
        };
    }, []);

    async function handleOpen() {
        requestRef.current?.abort();

        const controller = new AbortController();
        requestRef.current = controller;

        setData(null);
        setLoadError("");
        setCopyMessage("");
        setCopyError("");

        dialogRef.current?.showModal();

        try {
            const result = await getAtmozScope312Export(
                year,
                controller.signal
            );

            if (!controller.signal.aborted) {
                setData(result);
            }
        } catch (error: unknown) {
            if (!controller.signal.aborted) {
                setLoadError(
                    error instanceof Error
                        ? error.message
                        : "Kunde inte hämta exportunderlaget."
                );
            }
        }
    }

    async function handleCopy() {
        if (!data) return;

        setCopyMessage("");
        setCopyError("");

        try {
            await copyTextToClipboard(
                toAtmozScope312Tsv(data.rows, decimalSeparator)
            );

            setCopyMessage(
                `Kopierat. Klistra in i B15 på fliken "${ATMOZ_TAB}".`
            );
        } catch (error: unknown) {
            setCopyError(
                error instanceof Error
                    ? error.message
                    : "Kunde inte kopiera raderna."
            );
        }
    }

    return (
        <div className="mb-3">
            <button
                type="button"
                className="btn energy-outline-button"
                onClick={handleOpen}
            >
                Exportera helåret {year} till Atmoz
            </button>

            <dialog
                ref={dialogRef}
                className="energy-box"
                aria-labelledby="scope312-export-heading"
                onClose={() => requestRef.current?.abort()}
                style={{
                    width: "min(720px, calc(100vw - 2rem))",
                    maxHeight: "85vh",
                    overflowY: "auto",
                }}
            >
                <div className="d-flex justify-content-between align-items-start gap-3">
                    <h2 id="scope312-export-heading" className="h4">
                        Exportera Scope 3.12 – {year}
                    </h2>

                    <button
                        type="button"
                        className="btn btn-outline-secondary"
                        onClick={() => dialogRef.current?.close()}
                    >
                        Stäng
                    </button>
                </div>

                <p>
                    Exporten gäller hela kalenderåret, oavsett vilket
                    månadsfilter som visas på rapportsidan.
                </p>

                {loadError ? (
                    <div className="alert alert-danger" role="alert">
                        {loadError}
                    </div>
                ) : data === null ? (
                    <p>Hämtar exportunderlag...</p>
                ) : (
                    <>
                        <p>
                            Total känd materialvikt:{" "}
                            <strong>
                                {formatWeight(data.totalWeightKg)} kg
                            </strong>
                        </p>

                        {data.productsWithoutMaterials.length > 0 && (
                            <div className="alert alert-warning">
                                <p>
                                    Följande produkter saknar materialuppgifter
                                    och ingår inte i exportvikten:
                                </p>
                                <ul className="mb-0">
                                    {data.productsWithoutMaterials.map(
                                        (name, index) => (
                                            <li key={index}>{name}</li>
                                        )
                                    )}
                                </ul>
                            </div>
                        )}

                        {data.rows.length === 0 ? (
                            <p>
                                Det finns inga materialrader med positiv
                                vikt att exportera för {year}.
                            </p>
                        ) : (
                            <>
                                <fieldset className="mb-3">
                                    <legend className="fs-6">
                                        Decimaltecken i din Excel
                                    </legend>

                                    <label className="me-3">
                                        <input
                                            type="radio"
                                            name="scope312-decimal"
                                            checked={decimalSeparator === ","}
                                            onChange={() =>
                                                setDecimalSeparator(",")
                                            }
                                        />{" "}
                                        Komma
                                    </label>

                                    <label>
                                        <input
                                            type="radio"
                                            name="scope312-decimal"
                                            checked={decimalSeparator === "."}
                                            onChange={() =>
                                                setDecimalSeparator(".")
                                            }
                                        />{" "}
                                        Punkt
                                    </label>
                                </fieldset>

                                <button
                                    type="button"
                                    className="btn btn-primary"
                                    onClick={handleCopy}
                                >
                                    Kopiera {data.rows.length} rader
                                </button>

                                <p className="mt-3">
                                    Klistra in i cell B15, eller i kolumn B på
                                    första tomma raden, på fliken
                                    {" "}"{ATMOZ_TAB}".
                                </p>
                            </>
                        )}

                        <div className="alert alert-info">
                            <p>
                                Typ av avfall använder materialnamnen från
                                systemet. Kontrollera att de motsvarar
                                kategorierna i Atmoz.
                            </p>
                            <p>
                                Land lämnas tomt eftersom uppgiften saknas
                                i systemet.
                            </p>
                            <p className="mb-0">
                                Uppmätt/uppskattat följer registreringarna.
                                Materialvikternas kvalitet behöver
                                kontrolleras separat.
                            </p>
                        </div>
                    </>
                )}

                {copyMessage && (
                    <div className="alert alert-success" role="status">
                        {copyMessage}
                    </div>
                )}

                {copyError && (
                    <div className="alert alert-danger" role="alert">
                        {copyError}
                    </div>
                )}
            </dialog>
        </div>
    );
}