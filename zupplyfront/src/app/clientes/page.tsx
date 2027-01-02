"use client";

import { useEffect, useState, useRef } from "react";
import { apiRequest, lookupElectronicDocumentBySale } from "@/lib/api";
import { useAuth } from "@/components/AuthProvider";
import { Protected } from "@/components/Protected";
import { DevBlockHeader } from "@/components/DevBlockHeader";
import { useModalKeyboard } from "@/hooks/useModalKeyboard";
import { formatColombiaDateTime } from "@/lib/colombiaDate";

type Customer = {
  id: string;
  name: string;
  email: string;
  city: string;
  phone: string;
  address: string;
  type: "Natural" | "Juridica";
  identificationType: "CC" | "NIT";
  identificationNumber: string;
  priceTier: "Detal" | "Mayor" | "Especial";
  isCreditApproved: boolean;
  approvedCreditLimit: number;
  approvedPaymentTermDays: number;
  points: number;
  createdAt: string;
  updatedAt: string;
};

type CustomerSale = {
  id: string;
  createdAt: string;
  soldAt?: string;
  requestedDocumentType: string;
  grandTotal: number;
  paymentMeans: string;
  payments?: { method: string; amount: number }[];
  customerIdentification: string;
};

export default function ClientesPage() {
  const { user } = useAuth();
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [registeredCustomers, setRegisteredCustomers] = useState<Customer[]>([]);
  const [customerModalOpen, setCustomerModalOpen] = useState(false);
  const [customerSearch, setCustomerSearch] = useState("");
  const [selectedCustomerIndex, setSelectedCustomerIndex] = useState(-1);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [form, setForm] = useState({
    name: "",
    email: "",
    city: "",
    phone: "",
    address: "",
    type: "Natural" as Customer["type"],
    identificationType: "CC" as Customer["identificationType"],
    identificationNumber: "",
    priceTier: "Detal" as Customer["priceTier"],
    isCreditApproved: false,
    approvedCreditLimit: "",
    approvedPaymentTermDays: "",
  });
  const [error, setError] = useState("");
  const [historyCustomer, setHistoryCustomer] = useState<Customer | null>(null);
  const [historySales, setHistorySales] = useState<CustomerSale[]>([]);
  const [historyError, setHistoryError] = useState("");
  const [listSearch, setListSearch] = useState("");
  const nameInputRef = useRef<HTMLInputElement>(null);

  const tierBadgeClass = (tier: Customer["priceTier"] | undefined) => {
    if (tier === "Mayor") return "customer-tier-badge customer-tier-badge-mayor";
    if (tier === "Especial") return "customer-tier-badge customer-tier-badge-especial";
    return "customer-tier-badge";
  };

  const loadCustomers = async (term: string) => {
    const query = term.trim()
      ? `?search=${encodeURIComponent(term.trim())}`
      : "";
    const data = await apiRequest<Customer[]>(
      `/api/customers${query}`,
      undefined,
      user.token
    );
    setCustomers(data);
    return data;
  };

  const loadRegisteredCustomers = async () => {
    const data = await apiRequest<Customer[]>(
      "/api/customers",
      undefined,
      user.token
    );
    setRegisteredCustomers(data);
  };

  useEffect(() => {
    loadRegisteredCustomers().catch((err) =>
      setError(err instanceof Error ? err.message : "Error cargando clientes")
    );
  }, [user.token]);

  useEffect(() => {
    if (!customerModalOpen) return;

    loadCustomers("").catch((err) =>
      setError(err instanceof Error ? err.message : "Error cargando clientes")
    );
  }, [customerModalOpen]);

  useEffect(() => {
    if (!customerModalOpen) return;

    const timeout = setTimeout(() => {
      loadCustomers(customerSearch).catch((err) =>
        setError(
          err instanceof Error ? err.message : "Error cargando clientes"
        )
      );
    }, 250);

    return () => clearTimeout(timeout);
  }, [customerSearch, customerModalOpen]);

  useModalKeyboard({
    isOpen: customerModalOpen,
    onClose: () => {
      setCustomerModalOpen(false);
      setCustomerSearch("");
      setSelectedCustomerIndex(-1);
    },
    returnFocusRef: nameInputRef,
  });

  useModalKeyboard({
    isOpen: Boolean(historyCustomer),
    onClose: () => {
      setHistoryCustomer(null);
      setHistorySales([]);
      setHistoryError("");
    },
    returnFocusRef: nameInputRef,
  });

  const openSalesHistory = async (customer: Customer) => {
    setHistoryCustomer(customer);
    setHistoryError("");
    setHistorySales([]);
    try {
      const params = new URLSearchParams();
      params.set("customerId", customer.id);
      params.set("identification", customer.identificationNumber);
      const sales = await apiRequest<CustomerSale[]>(
        `/api/sales/by-customer?${params.toString()}`,
        undefined,
        user.token
      );
      setHistorySales(sales);
    } catch (err) {
      setHistoryError(err instanceof Error ? err.message : "Error cargando ventas del cliente");
    }
  };

  const openSaleTirilla = async (saleId: string) => {
    try {
      for (let attempt = 0; attempt < 12; attempt += 1) {
        const lookup = await lookupElectronicDocumentBySale<{ id: string }>(saleId, user.token);
        if (lookup.status === "ready") {
          window.open(`/documentos/${lookup.document.id}/tirilla`, "_blank", "noopener,noreferrer");
          return;
        }
        await new Promise((resolve) => setTimeout(resolve, 750));
      }
      setHistoryError("El documento electrónico todavía se está generando. Intenta de nuevo en unos segundos.");
    } catch (err) {
      setHistoryError(err instanceof Error ? err.message : "No se encontró la tirilla de esa venta");
    }
  };

  const visibleCustomers = registeredCustomers.filter((customer) => {
    const term = listSearch.trim().toLowerCase();
    if (!term) {
      return true;
    }
    return (
      customer.name.toLowerCase().includes(term) ||
      customer.identificationNumber.toLowerCase().includes(term) ||
      customer.city.toLowerCase().includes(term) ||
      customer.email.toLowerCase().includes(term)
    );
  });

  const resetForm = () => {
    setForm({
      name: "",
      email: "",
      city: "",
      phone: "",
      address: "",
      type: "Natural",
      identificationType: "CC",
      identificationNumber: "",
      priceTier: "Detal",
      isCreditApproved: false,
      approvedCreditLimit: "",
      approvedPaymentTermDays: "",
    });
    setEditingId(null);
  };

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError("");

    try {
      const payload = {
        ...form,
        priceTier: form.priceTier === "Mayor" || form.priceTier === "Especial" ? form.priceTier : "Detal",
        approvedCreditLimit: form.isCreditApproved
          ? Number(form.approvedCreditLimit || 0)
          : 0,
        approvedPaymentTermDays: form.isCreditApproved
          ? Number(form.approvedPaymentTermDays || 0)
          : 0,
      };

      if (editingId) {
        await apiRequest<Customer>(
          `/api/customers/${editingId}`,
          {
            method: "PUT",
            body: JSON.stringify(payload),
          },
          user.token
        );
      } else {
        await apiRequest<Customer>(
          "/api/customers",
          {
            method: "POST",
            body: JSON.stringify(payload),
          },
          user.token
        );
      }
      resetForm();
      await loadCustomers(customerSearch);
      await loadRegisteredCustomers();
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : editingId
            ? "Error actualizando cliente"
            : "Error creando cliente"
      );
    }
  };

  const handleEdit = (customer: Customer) => {
    setEditingId(customer.id);
    setForm({
      name: customer.name,
      email: customer.email,
      city: customer.city,
      phone: customer.phone,
      address: customer.address,
      type: customer.type,
      identificationType: customer.identificationType,
      identificationNumber: customer.identificationNumber,
      priceTier: customer.priceTier === "Mayor" || customer.priceTier === "Especial" ? customer.priceTier : "Detal",
      isCreditApproved: customer.isCreditApproved ?? false,
      approvedCreditLimit: String(customer.approvedCreditLimit ?? 0),
      approvedPaymentTermDays: String(customer.approvedPaymentTermDays ?? 0),
    });
  };

  const handleDelete = async (id: string) => {
    const confirmed = window.confirm(
      "¿Deseas eliminar este cliente? Esta acción no se puede deshacer."
    );
    if (!confirmed) return;

    setError("");
    try {
      await apiRequest<void>(
        `/api/customers/${id}`,
        { method: "DELETE" },
        user.token
      );
      if (editingId === id) {
        resetForm();
      }
      await loadCustomers(customerSearch);
      await loadRegisteredCustomers();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error eliminando cliente");
    }
  };

  return (
    <Protected module="clientes">
      <div className="space-y-6">
        <header className="page-header">
          <h2 className="text-xl font-semibold text-slate-900">Clientes</h2>
          <p className="text-sm text-slate-600">
            Gestiona los clientes y sus datos básicos.
          </p>
        </header>

        <form
          onSubmit={handleSubmit}
          className="dev-block-container customer-form-grid grid grid-cols-1 gap-4 rounded-xl bg-white p-4 shadow-sm md:grid-cols-2 lg:grid-cols-3"
        >
          <DevBlockHeader label="perla" />
          <div className="flex flex-col gap-1">
            <label className="text-xs font-medium text-zinc-600" htmlFor="customer-name">
              Nombre
            </label>
            <input
              id="customer-name"
              ref={nameInputRef}
              data-page-search
              className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
              placeholder="Nombre del cliente"
              value={form.name}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, name: event.target.value }))
              }
              onKeyDown={(event) => {
                if (event.key === "Enter") {
                  event.preventDefault();
                  setCustomerSearch(event.currentTarget.value);
                  setCustomerModalOpen(true);
                  setSelectedCustomerIndex(-1);
                }
              }}
              required
            />
          </div>
          <div className="flex flex-col gap-1">
            <label className="text-xs font-medium text-zinc-600" htmlFor="customer-email">
              Correo
            </label>
            <input
              id="customer-email"
              className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
              placeholder="Correo"
              value={form.email}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, email: event.target.value }))
              }
              required
            />
          </div>
          <div className="flex flex-col gap-1">
            <label className="text-xs font-medium text-zinc-600" htmlFor="customer-city">
              Ciudad
            </label>
            <input
              id="customer-city"
              className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
              placeholder="Ciudad"
              value={form.city}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, city: event.target.value }))
              }
              required
            />
          </div>
          <div className="flex flex-col gap-1">
            <label className="text-xs font-medium text-zinc-600" htmlFor="customer-phone">
              Teléfono
            </label>
            <input
              id="customer-phone"
              className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
              placeholder="Teléfono"
              value={form.phone}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, phone: event.target.value }))
              }
              required
            />
          </div>
          <div className="flex flex-col gap-1 md:col-span-2">
            <label className="text-xs font-medium text-zinc-600" htmlFor="customer-address">
              Dirección
            </label>
            <input
              id="customer-address"
              className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
              placeholder="Dirección"
              value={form.address}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, address: event.target.value }))
              }
              required
            />
          </div>
          <div className="flex flex-col gap-1">
            <label className="text-xs font-medium text-zinc-600" htmlFor="customer-type">
              Tipo de cliente
            </label>
            <select
              id="customer-type"
              className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
              value={form.type}
              onChange={(event) =>
                setForm((prev) => ({
                  ...prev,
                  type: event.target.value as Customer["type"],
                }))
              }
            >
              <option value="Natural">Persona natural</option>
              <option value="Juridica">Persona jurídica</option>
            </select>
          </div>
          <div className="flex flex-col gap-1">
            <label className="text-xs font-medium text-zinc-600" htmlFor="customer-id-type">
              Tipo de identificación
            </label>
            <select
              id="customer-id-type"
              className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
              value={form.identificationType}
              onChange={(event) =>
                setForm((prev) => ({
                  ...prev,
                  identificationType:
                    event.target.value as Customer["identificationType"],
                }))
              }
            >
              <option value="CC">CC</option>
              <option value="NIT">NIT</option>
            </select>
          </div>
          <div className="flex flex-col gap-1">
            <label className="text-xs font-medium text-zinc-600" htmlFor="customer-id">
              Número de identificación
            </label>
            <input
              id="customer-id"
              className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
              placeholder="Número de identificación"
              value={form.identificationNumber}
              onChange={(event) =>
                setForm((prev) => ({
                  ...prev,
                  identificationNumber: event.target.value,
                }))
              }
              required
            />
          </div>
          <div className="flex flex-col gap-1">
            <label className="text-xs font-medium text-zinc-600" htmlFor="customer-price-tier">
              Tipo de cliente / Tarifa
            </label>
            <select
              id="customer-price-tier"
              className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
              value={form.priceTier}
              onChange={(event) =>
                setForm((prev) => ({
                  ...prev,
                  priceTier: event.target.value as Customer["priceTier"],
                }))
              }
            >
              <option value="Detal">Detal</option>
              <option value="Mayor">Mayor</option>
              <option value="Especial">Especial</option>
            </select>
          </div>
          <div className="flex flex-col gap-1">
            <label className="text-xs font-medium text-zinc-600" htmlFor="customer-credit">
              Crédito aprobado
            </label>
            <select
              id="customer-credit"
              className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
              value={form.isCreditApproved ? "true" : "false"}
              onChange={(event) =>
                setForm((prev) => ({
                  ...prev,
                  isCreditApproved: event.target.value === "true",
                  approvedCreditLimit:
                    event.target.value === "true" ? prev.approvedCreditLimit : "",
                  approvedPaymentTermDays:
                    event.target.value === "true"
                      ? prev.approvedPaymentTermDays
                      : "",
                }))
              }
            >
              <option value="false">No aprobado</option>
              <option value="true">Aprobado</option>
            </select>
          </div>
          {form.isCreditApproved && (
            <>
              <div className="flex flex-col gap-1">
                <label
                  className="text-xs font-medium text-zinc-600"
                  htmlFor="customer-credit-limit"
                >
                  Cupo aprobado
                </label>
                <input
                  id="customer-credit-limit"
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                  placeholder="Cupo aprobado"
                  type="number"
                  min="0"
                  value={form.approvedCreditLimit}
                  onChange={(event) =>
                    setForm((prev) => ({
                      ...prev,
                      approvedCreditLimit: event.target.value,
                    }))
                  }
                  required
                />
              </div>
              <div className="flex flex-col gap-1">
                <label
                  className="text-xs font-medium text-zinc-600"
                  htmlFor="customer-credit-days"
                >
                  Días permitidos
                </label>
                <input
                  id="customer-credit-days"
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                  placeholder="Días permitidos"
                  type="number"
                  min="1"
                  value={form.approvedPaymentTermDays}
                  onChange={(event) =>
                    setForm((prev) => ({
                      ...prev,
                      approvedPaymentTermDays: event.target.value,
                    }))
                  }
                  required
                />
              </div>
            </>
          )}
          <div className="flex flex-wrap items-end gap-2 md:col-span-2 lg:col-span-3">
            <button className="btn-primary">
              {editingId ? "Guardar cambios" : "Crear cliente"}
            </button>
            {editingId && (
              <>
                <button
                  type="button"
                  onClick={() => handleDelete(editingId)}
                  className="btn-secondary"
                >
                  Eliminar
                </button>
              <button
                type="button"
                onClick={resetForm}
                className="btn-secondary"
              >
                Cancelar
              </button>
              </>
            )}
          </div>
          {error && (
            <p className="md:col-span-2 lg:col-span-3 text-sm text-rose-600">{error}</p>
          )}
        </form>
        <div className="dev-block-container rounded-xl bg-white p-4 shadow-sm">
          <div className="customer-list-toolbar flex flex-col gap-3 md:flex-row md:items-end md:justify-between">
            <h3 className="text-sm font-semibold text-zinc-800">Clientes registrados</h3>
            <input
              className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm md:max-w-sm"
              placeholder="Filtrar por nombre, CC/NIT, ciudad o correo"
              value={listSearch}
              onChange={(event) => setListSearch(event.target.value)}
            />
          </div>
          <div className="mt-3 overflow-x-auto rounded-md border border-zinc-200">
            <table className="w-full min-w-[720px] table-fixed text-sm">
              <thead className="bg-zinc-50 text-left text-xs uppercase text-zinc-600">
                <tr>
                  <th className="w-[24%] px-3 py-2">Nombre</th>
                  <th className="w-[20%] px-3 py-2">Identificación</th>
                  <th className="w-[16%] px-3 py-2">Tipo de cliente / Tarifa</th>
                  <th className="w-[14%] px-3 py-2">Ciudad</th>
                  <th className="w-[26%] px-3 py-2 text-right">Acciones</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-zinc-100">
                {visibleCustomers.map((customer) => (
                  <tr key={customer.id}>
                    <td className="px-3 py-2 font-medium text-zinc-900">{customer.name}</td>
                    <td className="px-3 py-2 text-zinc-700">
                      {customer.identificationType} {customer.identificationNumber}
                    </td>
                    <td className="px-3 py-2">
                      <span className={tierBadgeClass(customer.priceTier)}>
                        {customer.priceTier === "Mayor" || customer.priceTier === "Especial"
                          ? customer.priceTier
                          : "Detal"}
                      </span>
                    </td>
                    <td className="px-3 py-2 text-zinc-700">{customer.city}</td>
                    <td className="px-3 py-2">
                      <div className="customer-row-actions">
                        <button
                          type="button"
                          className="btn-secondary text-xs"
                          onClick={() => {
                            void openSalesHistory(customer);
                          }}
                        >
                          Ver ventas
                        </button>
                        <button
                          type="button"
                          className="btn-secondary text-xs"
                          onClick={() => handleEdit(customer)}
                        >
                          Editar
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
                {visibleCustomers.length === 0 && (
                  <tr>
                    <td colSpan={5} className="px-3 py-4 text-center text-zinc-500">
                      No hay clientes registrados.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        </div>
        {customerModalOpen && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
            <div className="dev-block-container w-full max-w-3xl rounded-xl bg-white p-4 shadow-lg">
              <DevBlockHeader label="pampa" />
              <div className="flex items-center justify-between">
                <h3 className="text-sm font-semibold text-zinc-800">
                  Buscar cliente
                </h3>
                <button
                  onClick={() => setCustomerModalOpen(false)}
                  className="btn-secondary text-xs"
                >
                  Cerrar
                </button>
              </div>

              <div className="mt-3">
                <input
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                  placeholder="Busca por nombre, correo, ciudad, teléfono o CC/NIT"
                  value={customerSearch}
                  autoFocus
                  onChange={(event) => {
                    setCustomerSearch(event.target.value);
                    setSelectedCustomerIndex(-1);
                  }}
                  onKeyDown={(event) => {
                    if (
                      event.key === "ArrowDown" ||
                      (event.key === "Tab" && !event.shiftKey)
                    ) {
                      event.preventDefault();
                      setSelectedCustomerIndex((prev) =>
                        prev < customers.length - 1 ? prev + 1 : 0
                      );
                    } else if (
                      event.key === "ArrowUp" ||
                      (event.key === "Tab" && event.shiftKey)
                    ) {
                      event.preventDefault();
                      setSelectedCustomerIndex((prev) =>
                        prev > 0 ? prev - 1 : customers.length - 1
                      );
                    } else if (
                      event.key === "Enter" &&
                      selectedCustomerIndex >= 0
                    ) {
                      event.preventDefault();
                      const customer = customers[selectedCustomerIndex];
                      if (customer) {
                        handleEdit(customer);
                        setCustomerModalOpen(false);
                        setSelectedCustomerIndex(-1);
                        setTimeout(() => nameInputRef.current?.focus(), 0);
                      }
                    }
                  }}
                />
              </div>

              <div className="mt-4 max-h-72 overflow-auto rounded-md border border-zinc-100">
                {customers.map((customer, index) => (
                  <button
                    key={customer.id}
                    onClick={() => {
                      handleEdit(customer);
                      setCustomerModalOpen(false);
                      setSelectedCustomerIndex(-1);
                      setTimeout(() => nameInputRef.current?.focus(), 0);
                    }}
                    className={`flex w-full flex-col gap-1 border-b border-zinc-100 px-3 py-3 text-left text-sm hover:bg-zinc-50 ${index === selectedCustomerIndex ? "bg-zinc-100" : ""}`}
                  >
                    <span className="font-medium text-zinc-900">
                      {customer.name}
                    </span>
                    <span className="text-xs text-zinc-500">
                      {customer.identificationType} {customer.identificationNumber} ·{" "}
                      {customer.city} · {customer.phone}
                    </span>
                    <span className={tierBadgeClass(customer.priceTier)}>
                      {customer.priceTier === "Mayor" || customer.priceTier === "Especial"
                        ? customer.priceTier
                        : "Detal"}
                    </span>
                    <span className="text-xs text-zinc-400">
                      {customer.email} · {customer.address}
                    </span>
                    <span className="customer-row-actions mt-2">
                      <span
                        className="btn-secondary text-xs"
                        onClick={(event) => {
                          event.stopPropagation();
                          setCustomerModalOpen(false);
                          void openSalesHistory(customer);
                        }}
                      >
                        Ver ventas
                      </span>
                    </span>
                  </button>
                ))}
                {customers.length === 0 && (
                  <div className="px-3 py-6 text-center text-xs text-zinc-500">
                    No hay resultados.
                  </div>
                )}
              </div>
            </div>
          </div>
        )}
        {historyCustomer && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
            <div className="dev-block-container w-full max-w-3xl rounded-xl bg-white p-4 shadow-lg">
              <div className="flex items-center justify-between gap-3">
                <div>
                  <h3 className="text-sm font-semibold text-zinc-800">
                    Ventas de {historyCustomer.name}
                  </h3>
                  <p className="text-xs text-zinc-600">
                    {historyCustomer.identificationType} {historyCustomer.identificationNumber} · hora de Colombia
                  </p>
                </div>
                <button
                  type="button"
                  onClick={() => {
                    setHistoryCustomer(null);
                    setHistorySales([]);
                    setHistoryError("");
                  }}
                  className="btn-secondary text-xs"
                >
                  Cerrar
                </button>
              </div>
              {historyError && <p className="mt-3 text-sm text-rose-600">{historyError}</p>}
              <div className="mt-4 max-h-80 overflow-auto rounded-md border border-zinc-100">
                {historySales.map((sale) => (
                  <div key={sale.id} className="border-b border-zinc-100 px-3 py-3 text-sm">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <span className="font-medium text-zinc-900">
                        {formatColombiaDateTime(sale.soldAt || sale.createdAt)}
                      </span>
                      <span className="font-semibold text-zinc-900">
                        ${sale.grandTotal.toLocaleString("es-CO", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                      </span>
                    </div>
                    <p className="mt-1 text-xs text-zinc-600">
                      {sale.requestedDocumentType} · {sale.id}
                    </p>
                    <p className="text-xs text-zinc-600">
                      Pagos:{" "}
                      {(sale.payments && sale.payments.length > 0
                        ? sale.payments.map((payment) => `${payment.method} $${payment.amount.toFixed(2)}`).join(" · ")
                        : sale.paymentMeans) || "—"}
                    </p>
                    <button
                      type="button"
                      className="mt-2 text-xs text-blue-700 underline"
                      onClick={() => {
                        void openSaleTirilla(sale.id);
                      }}
                    >
                      Ver tirilla
                    </button>
                  </div>
                ))}
                {historySales.length === 0 && !historyError && (
                  <div className="px-3 py-6 text-center text-xs text-zinc-500">
                    Este cliente no tiene ventas registradas.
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
