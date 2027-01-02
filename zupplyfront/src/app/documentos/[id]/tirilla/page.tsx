"use client";

import { useEffect, useState } from "react";
import { useParams } from "next/navigation";
import { apiRequest } from "@/lib/api";
import { formatColombiaDateTime } from "@/lib/colombiaDate";
import { useAuth } from "@/components/AuthProvider";
import { Protected } from "@/components/Protected";

type Tax = {
  codigo: string;
  nombre: string;
  porcentaje: number;
  valor: number;
  perUnitAmount?: number;
  baseUnitMeasure?: number;
  esTarifaNominal?: boolean;
  rateLabel?: string;
};

function taxRateLabel(tax: Tax): string {
  if (tax.rateLabel) {
    return tax.rateLabel;
  }
  if (tax.codigo === "34" || tax.codigo === "10") {
    const amount = tax.perUnitAmount && tax.perUnitAmount > 0 ? tax.perUnitAmount : tax.porcentaje;
    return `$${amount} / 100 ml`;
  }
  if (tax.codigo === "22") {
    const amount = tax.perUnitAmount && tax.perUnitAmount > 0 ? tax.perUnitAmount : tax.porcentaje;
    return `$${amount} / bolsa`;
  }
  return `${tax.porcentaje} %`;
}
type Line = {
  descripcion: string;
  cantidad: number;
  valorUnitario: number;
  valorTotal: number;
  impuestos: Tax[];
};
type Receipt = {
  numeroDocumento: string;
  tipoDocumento: string;
  estado: string;
  fechaEmision: string;
  emisorNombre: string;
  emisorNit: string;
  clienteNombre: string;
  clienteIdentificacion: string;
  resolucion: string;
  prefijo: string;
  rangoDesde: number;
  rangoHasta: number;
  resolucionDesde?: string;
  resolucionHasta?: string;
  cufeCude: string;
  qrUrl: string;
  subtotal: number;
  totalImpuestos: number;
  total: number;
  lineas: Line[];
  pagos?: { metodoPago: string; valor: number }[];
};

export default function TirillaPage() {
  const params = useParams<{ id: string }>();
  const { user } = useAuth();
  const token = user.token;
  const [receipt, setReceipt] = useState<Receipt | null>(null);
  const [width, setWidth] = useState<58 | 80>(80);
  const [qrSvg, setQrSvg] = useState("");
  const [error, setError] = useState("");

  useEffect(() => {
    if (!token || !params.id) return;
    apiRequest<Receipt>(`/api/documentoselectronicos/${params.id}/tirilla`, {}, token)
      .then(setReceipt)
      .catch((err: Error) => setError(err.message));
  }, [token, params.id]);

  useEffect(() => {
    if (!receipt?.qrUrl) return;
    import("qrcode")
      .then((QR) => QR.toString(receipt.qrUrl, { type: "svg", margin: 1, width: width === 58 ? 120 : 150 }))
      .then(setQrSvg)
      .catch(() => setQrSvg(""));
  }, [receipt, width]);

  return (
    <Protected>
      <div className="space-y-4">
        <div className="no-print flex flex-wrap items-center gap-3">
          <button className={width === 58 ? "btn-primary" : "btn-secondary"} onClick={() => setWidth(58)}>
            58 mm
          </button>
          <button className={width === 80 ? "btn-primary" : "btn-secondary"} onClick={() => setWidth(80)}>
            80 mm
          </button>
          <button className="btn-primary" onClick={() => window.print()}>
            Imprimir
          </button>
        </div>
        {error && <p className="text-sm text-red-700">{error}</p>}
        {receipt && (
          <article
            className="thermal-receipt mx-auto bg-white p-3 text-black"
            style={{ width: `${width}mm`, fontFamily: "ui-monospace, monospace", fontSize: width === 58 ? 11 : 12 }}
          >
            <h1 className="text-center text-sm font-bold">{receipt.emisorNombre}</h1>
            <p className="text-center">NIT {receipt.emisorNit}</p>
            <p className="text-center">{receipt.tipoDocumento}</p>
            <p className="text-center font-semibold">{receipt.numeroDocumento}</p>
            <p>Fecha: {formatColombiaDateTime(receipt.fechaEmision)}</p>
            <p>Cliente: {receipt.clienteNombre}</p>
            <p>ID: {receipt.clienteIdentificacion}</p>
            <p>Res: {receipt.resolucion}</p>
            <p>
              Prefijo {receipt.prefijo} · {receipt.rangoDesde}-{receipt.rangoHasta}
            </p>
            <hr className="my-2 border-black" />
            {receipt.lineas.map((line, index) => (
              <div key={index} className="mb-2">
                <p>{line.descripcion}</p>
                <p>
                  {line.cantidad} x {line.valorUnitario.toFixed(2)} = {line.valorTotal.toFixed(2)}
                </p>
                {line.impuestos.map((tax, taxIndex) => (
                  <p key={taxIndex}>
                    {tax.nombre} {tax.codigo} {taxRateLabel(tax)}: {tax.valor.toFixed(2)}
                  </p>
                ))}
              </div>
            ))}
            <hr className="my-2 border-black" />
            <p>Subtotal: {receipt.subtotal.toFixed(2)}</p>
            <p>Impuestos: {receipt.totalImpuestos.toFixed(2)}</p>
            <p className="font-bold">Total: {receipt.total.toFixed(2)}</p>
            {(receipt.pagos ?? []).length > 0 && (
              <>
                <hr className="my-2 border-black" />
                <p className="font-semibold">Pagos</p>
                {(receipt.pagos ?? []).map((pago, index) => (
                  <p key={index}>
                    {pago.metodoPago}: {pago.valor.toFixed(2)}
                  </p>
                ))}
              </>
            )}
            <p className="mt-2 break-all text-[10px]">CUFE/CUDE: {receipt.cufeCude}</p>
            {qrSvg && <div className="mt-2 flex justify-center" dangerouslySetInnerHTML={{ __html: qrSvg }} />}
            <p className="mt-2 text-center text-[10px]">Representación gráfica DIAN</p>
          </article>
        )}
      </div>
      <style jsx global>{`
        @media print {
          .no-print,
          aside,
          nav {
            display: none !important;
          }
          body {
            background: white !important;
          }
        }
      `}</style>
    </Protected>
  );
}
