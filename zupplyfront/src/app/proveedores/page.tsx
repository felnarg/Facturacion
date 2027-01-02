"use client";

import { useEffect, useState } from "react";
import { apiRequest } from "@/lib/api";
import { useAuth } from "@/components/AuthProvider";
import { Protected } from "@/components/Protected";
import { DevBlockHeader } from "@/components/DevBlockHeader";
import { useModalKeyboard } from "@/hooks/useModalKeyboard";
import { formatColombiaDateTime } from "@/lib/colombiaDate";

type Supplier = {
  id: string;
  name: string;
  contactName: string;
  phone: string;
  email: string;
  address: string;
  taxId: string;
};

type SupplierPurchase = {
  id: string;
  productName: string;
  quantity: number;
  supplierInvoiceNumber: string;
  status: string;
  createdAt: string;
  receivedAt?: string | null;
};

const emptyForm = {
  name: "",
  contactName: "",
  phone: "",
  email: "",
  address: "",
  taxId: "",
};

export default function ProveedoresPage() {
  const { user } = useAuth();
  const [suppliers, setSuppliers] = useState<Supplier[]>([]);
  const [form, setForm] = useState({ ...emptyForm });
  const [editing, setEditing] = useState<Supplier | null>(null);
  const [search, setSearch] = useState("");
  const [error, setError] = useState("");
  const [historySupplier, setHistorySupplier] = useState<Supplier | null>(null);
  const [historyPurchases, setHistoryPurchases] = useState<SupplierPurchase[]>([]);
  const [historyError, setHistoryError] = useState("");

  const loadSuppliers = async (term?: string) => {
    const query = term ? `?search=${encodeURIComponent(term)}` : "";
    const data = await apiRequest<Supplier[]>(
      `/api/suppliers${query}`,
      undefined,
      user.token
    );
    setSuppliers(data);
  };

  useEffect(() => {
    loadSuppliers().catch((err) =>
      setError(
        err instanceof Error ? err.message : "Error cargando proveedores"
      )
    );
  }, []);

  useEffect(() => {
    const handler = setTimeout(() => {
      loadSuppliers(search).catch((err) =>
        setError(
          err instanceof Error ? err.message : "Error filtrando proveedores"
        )
      );
    }, 250);

    return () => clearTimeout(handler);
  }, [search]);

  useModalKeyboard({
    isOpen: Boolean(historySupplier),
    onClose: () => {
      setHistorySupplier(null);
      setHistoryPurchases([]);
      setHistoryError("");
    },
  });

  const openPurchaseHistory = async (supplier: Supplier) => {
    setHistorySupplier(supplier);
    setHistoryError("");
    setHistoryPurchases([]);
    try {
      const purchases = await apiRequest<SupplierPurchase[]>(
        `/api/purchases?supplierId=${encodeURIComponent(supplier.id)}`,
        undefined,
        user.token
      );
      setHistoryPurchases(purchases);
    } catch (err) {
      setHistoryError(err instanceof Error ? err.message : "Error cargando compras del proveedor");
    }
  };

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError("");

    if (!form.taxId.trim()) {
      setError("El NIT o CC del proveedor es obligatorio.");
      return;
    }

    const payload = {
      name: form.name,
      contactName: form.contactName,
      phone: form.phone,
      email: form.email,
      address: form.address,
      taxId: form.taxId.trim(),
    };

    try {
      if (editing) {
        await apiRequest<Supplier>(
          `/api/suppliers/${editing.id}`,
          {
            method: "PUT",
            body: JSON.stringify(payload),
          },
          user.token
        );
        setEditing(null);
      } else {
        await apiRequest<Supplier>(
          "/api/suppliers",
          {
            method: "POST",
            body: JSON.stringify(payload),
          },
          user.token
        );
      }

      setForm({ ...emptyForm });
      await loadSuppliers(search);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error guardando proveedor");
    }
  };

  const handleEdit = (supplier: Supplier) => {
    setEditing(supplier);
    setForm({
      name: supplier.name,
      contactName: supplier.contactName,
      phone: supplier.phone,
      email: supplier.email,
      address: supplier.address,
      taxId: supplier.taxId ?? "",
    });
  };

  const handleDelete = async (id: string) => {
    if (!confirm("¿Seguro que deseas eliminar este proveedor?")) {
      return;
    }

    await apiRequest(
      `/api/suppliers/${id}`,
      { method: "DELETE" },
      user.token
    );
    await loadSuppliers(search);
  };

  return (
    <Protected module="compras">
      <div className="space-y-6">
        <header className="page-header">
          <h2 className="text-xl font-semibold text-slate-900">Proveedores</h2>
          <p className="text-sm text-slate-600">
            Gestiona el catálogo de proveedores.
          </p>
        </header>

        <div className="dev-block-container rounded-xl bg-white p-4 shadow-sm">
          <DevBlockHeader label="delta" />
          <input
            data-page-search
            className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
            placeholder="Buscar por nombre, NIT o CC, email, contacto o teléfono"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
          />
        </div>

        <form
          onSubmit={handleSubmit}
          className="dev-block-container grid gap-3 rounded-xl bg-white p-4 shadow-sm md:grid-cols-2"
        >
          <DevBlockHeader label="cobre" />
          <input
            className="rounded-md border border-zinc-200 px-3 py-2 text-sm"
            placeholder="NIT o CC"
            value={form.taxId}
            onChange={(event) =>
              setForm((prev) => ({ ...prev, taxId: event.target.value }))
            }
            required
          />
          <input
            className="rounded-md border border-zinc-200 px-3 py-2 text-sm"
            placeholder="Nombre"
            value={form.name}
            onChange={(event) =>
              setForm((prev) => ({ ...prev, name: event.target.value }))
            }
            required
          />
          <input
            className="rounded-md border border-zinc-200 px-3 py-2 text-sm"
            placeholder="Contacto"
            value={form.contactName}
            onChange={(event) =>
              setForm((prev) => ({ ...prev, contactName: event.target.value }))
            }
          />
          <input
            className="rounded-md border border-zinc-200 px-3 py-2 text-sm"
            placeholder="Teléfono"
            value={form.phone}
            onChange={(event) =>
              setForm((prev) => ({ ...prev, phone: event.target.value }))
            }
          />
          <input
            className="rounded-md border border-zinc-200 px-3 py-2 text-sm"
            placeholder="Email"
            value={form.email}
            onChange={(event) =>
              setForm((prev) => ({ ...prev, email: event.target.value }))
            }
          />
          <input
            className="md:col-span-2 rounded-md border border-zinc-200 px-3 py-2 text-sm"
            placeholder="Dirección"
            value={form.address}
            onChange={(event) =>
              setForm((prev) => ({ ...prev, address: event.target.value }))
            }
          />
          <div className="md:col-span-2 flex items-center gap-3">
            <button className="btn-primary">
              {editing ? "Actualizar" : "Crear"}
            </button>
            {editing && (
              <button
                type="button"
                onClick={() => {
                  setEditing(null);
                  setForm({ ...emptyForm });
                }}
                className="btn-secondary"
              >
                Cancelar
              </button>
            )}
          </div>
          {error && (
            <p className="md:col-span-2 text-sm text-rose-600">{error}</p>
          )}
        </form>

        <div className="dev-block-container overflow-hidden rounded-xl border border-zinc-200 bg-white">
          <DevBlockHeader label="faro" />
          <table className="w-full text-sm">
            <thead className="bg-zinc-50 text-left text-xs uppercase text-zinc-500">
              <tr>
                <th className="px-4 py-3">Nombre</th>
                <th className="px-4 py-3">NIT o CC</th>
                <th className="px-4 py-3">Contacto</th>
                <th className="px-4 py-3">Email</th>
                <th className="px-4 py-3">Teléfono</th>
                <th className="px-4 py-3"></th>
              </tr>
            </thead>
            <tbody>
              {suppliers.map((supplier) => (
                <tr key={supplier.id} className="border-t border-zinc-100">
                  <td className="px-4 py-3">{supplier.name}</td>
                  <td className="px-4 py-3">{supplier.taxId || "—"}</td>
                  <td className="px-4 py-3">{supplier.contactName}</td>
                  <td className="px-4 py-3">{supplier.email}</td>
                  <td className="px-4 py-3">{supplier.phone}</td>
                  <td className="px-4 py-3 text-right">
                    <button
                      onClick={() => {
                        void openPurchaseHistory(supplier);
                      }}
                      className="mr-2 text-xs text-blue-600"
                    >
                      Ver compras
                    </button>
                    <button
                      onClick={() => handleEdit(supplier)}
                      className="mr-2 text-xs text-blue-600"
                    >
                      Editar
                    </button>
                    <button
                      onClick={() => handleDelete(supplier.id)}
                      className="text-xs text-rose-600"
                    >
                      Eliminar
                    </button>
                  </td>
                </tr>
              ))}
              {suppliers.length === 0 && (
                <tr>
                  <td
                    colSpan={6}
                    className="px-4 py-6 text-center text-sm text-zinc-500"
                  >
                    No hay proveedores registrados.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
        {historySupplier && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
            <div className="dev-block-container w-full max-w-3xl rounded-xl bg-white p-4 shadow-lg">
              <div className="flex items-center justify-between gap-3">
                <div>
                  <h3 className="text-sm font-semibold text-zinc-800">
                    Compras de {historySupplier.name}
                  </h3>
                  <p className="text-xs text-zinc-600">
                    NIT o CC {historySupplier.taxId || "—"} · hora de Colombia
                  </p>
                </div>
                <button
                  type="button"
                  className="btn-secondary text-xs"
                  onClick={() => {
                    setHistorySupplier(null);
                    setHistoryPurchases([]);
                    setHistoryError("");
                  }}
                >
                  Cerrar
                </button>
              </div>
              {historyError && <p className="mt-3 text-sm text-rose-600">{historyError}</p>}
              <div className="mt-4 max-h-80 overflow-auto rounded-md border border-zinc-100">
                {historyPurchases.map((purchase) => (
                  <div key={purchase.id} className="border-b border-zinc-100 px-3 py-3 text-sm">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <span className="font-medium text-zinc-900">
                        {formatColombiaDateTime(purchase.createdAt)}
                      </span>
                      <span className="text-xs font-semibold uppercase text-zinc-700">
                        {purchase.status}
                      </span>
                    </div>
                    <p className="mt-1 text-xs text-zinc-600">
                      Factura {purchase.supplierInvoiceNumber} · {purchase.productName} × {purchase.quantity}
                    </p>
                  </div>
                ))}
                {historyPurchases.length === 0 && !historyError && (
                  <div className="px-3 py-6 text-center text-xs text-zinc-500">
                    Este proveedor no tiene compras registradas.
                  </div>
                )}
              </div>
            </div>
          </div>
        )}
      </div>
    </Protected>
  );
}
