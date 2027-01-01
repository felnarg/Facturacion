"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { apiRequest } from "@/lib/api";
import { formatColombiaDateTime } from "@/lib/colombiaDate";
import { useAuth } from "@/components/AuthProvider";
import { Protected } from "@/components/Protected";
import { DevBlockHeader } from "@/components/DevBlockHeader";

type Documento = {
  id: string;
  numeroDocumento: string;
  tipoDocumento: number;
  estado: number;
  cufe?: string;
  saleId?: string;
  fechaEmision: string;
  respuestaDian?: string;
  trackId?: string;
  fechaLimiteContingencia?: string;
};

const TIPO: Record<number, string> = {
  1: "FEV",
  4: "Nota crédito",
  5: "Nota débito",
  7: "POS",
  8: "Ajuste POS",
};

const ESTADO: Record<number, string> = {
  1: "Pendiente",
  2: "Generado",
  3: "Firmado",
  5: "Transmitido",
  6: "Aceptado",
  7: "Rechazado",
  8: "Contingencia",
  9: "Borrador",
  10: "Pendiente contingencia",
  11: "Contingencia DIAN",
  12: "Contingencia vencida",
};

export default function DocumentosPage() {
  const { user } = useAuth();
  const token = user.token;
  const [documentos, setDocumentos] = useState<Documento[]>([]);
  const [error, setError] = useState("");
  const [busyId, setBusyId] = useState<string | null>(null);

  async function load() {
    if (!token) return;
    const response = await apiRequest<{ data: Documento[] }>(
      "/api/documentoselectronicos?page=1&pageSize=50",
      {},
      token
    );
    setDocumentos(response.data ?? []);
  }

  useEffect(() => {
    load().catch((err: Error) => setError(err.message));
  }, [token]);

  async function run(id: string, action: () => Promise<void>) {
    setBusyId(id);
    setError("");
    try {
      await action();
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error");
    } finally {
      setBusyId(null);
    }
  }

  return (
    <Protected>
      <div className="space-y-6">
        <header className="dev-block-container rounded-xl bg-white p-6 shadow-sm">
          <DevBlockHeader label="sol" />
          <h2 className="text-2xl font-semibold text-zinc-900">Documentos electrónicos</h2>
          <p className="text-sm text-zinc-600">
            Emisión DIAN, retransmisión, contingencia y notas crédito/débito.
          </p>
        </header>

        {error && (
          <div className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</div>
        )}

        <div className="overflow-x-auto rounded-xl bg-white shadow-sm">
          <table className="min-w-full text-left text-sm text-zinc-800">
            <thead className="bg-zinc-100 text-zinc-700">
              <tr>
                <th className="px-4 py-3">Número</th>
                <th className="px-4 py-3">Tipo</th>
                <th className="px-4 py-3">Estado</th>
                <th className="px-4 py-3">Fecha</th>
                <th className="px-4 py-3">CUFE/CUDE</th>
                <th className="px-4 py-3">Acciones</th>
              </tr>
            </thead>
            <tbody>
              {documentos.map((doc) => (
                <tr key={doc.id} className="border-t border-zinc-200">
                  <td className="px-4 py-3 font-medium text-zinc-900">{doc.numeroDocumento}</td>
                  <td className="px-4 py-3">{TIPO[doc.tipoDocumento] ?? doc.tipoDocumento}</td>
                  <td className="px-4 py-3">{ESTADO[doc.estado] ?? doc.estado}</td>
                  <td className="px-4 py-3 text-zinc-800">{formatColombiaDateTime(doc.fechaEmision)}</td>
                  <td className="max-w-xs truncate px-4 py-3 text-xs text-zinc-600">{doc.cufe || "—"}</td>
                  <td className="px-4 py-3">
                    <div className="flex flex-wrap gap-2">
                      {doc.estado === 9 && (
                        <button
                          className="btn-primary"
                          disabled={busyId === doc.id}
                          onClick={() =>
                            run(doc.id, async () => {
                              await apiRequest(`/api/documentoselectronicos/${doc.id}/emitir`, { method: "POST" }, token);
                            })
                          }
                        >
                          Emitir
                        </button>
                      )}
                      <button
                        className="btn-secondary"
                        disabled={busyId === doc.id}
                        onClick={() =>
                          run(doc.id, async () => {
                            await apiRequest(`/api/documentoselectronicos/${doc.id}/retransmitir`, { method: "POST" }, token);
                          })
                        }
                      >
                        Retransmitir
                      </button>
                      {(doc.tipoDocumento === 1 || doc.tipoDocumento === 7) && doc.cufe && (
                        <button
                          className="btn-secondary"
                          disabled={busyId === doc.id}
                          onClick={() =>
                            run(doc.id, async () => {
                              await apiRequest(
                                "/api/documentoselectronicos/notas",
                                {
                                  method: "POST",
                                  body: JSON.stringify({
                                    documentoReferenciaId: doc.id,
                                    tipoDocumento: doc.tipoDocumento === 7 ? 8 : 4,
                                    codigoDiscrepancia: "2",
                                    descripcionDiscrepancia: "Anulación del documento electrónico",
                                  }),
                                },
                                token
                              );
                            })
                          }
                        >
                          Nota crédito
                        </button>
                      )}
                      <Link className="btn-secondary" href={`/documentos/${doc.id}/tirilla`}>
                        Tirilla
                      </Link>
                    </div>
                  </td>
                </tr>
              ))}
              {documentos.length === 0 && (
                <tr>
                  <td className="px-4 py-6 text-zinc-600" colSpan={6}>
                    No hay documentos electrónicos para este tenant.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>
    </Protected>
  );
}
