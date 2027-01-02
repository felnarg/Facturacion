"use client";

import { useEffect, useMemo, useState, useRef } from "react";
import { apiRequest, lookupElectronicDocumentBySale } from "@/lib/api";
import { useAuth } from "@/components/AuthProvider";
import { Protected } from "@/components/Protected";
import { DevBlockHeader } from "@/components/DevBlockHeader";
import { ResizableInputGroup } from "@/components/ResizableInputGroup";
import { useModalKeyboard } from "@/hooks/useModalKeyboard";
import { identificationsMatch, normalizeIdentification } from "@/lib/identification";
import {
  exactProductCodeMatches,
  resolveExactCodeLookup,
  uniqueProductsById,
} from "@/lib/productCodes";
import {
  isRegisterSaleShortcut,
  shouldConfirmCheckoutOnEnter,
} from "@/lib/checkoutKeyboard";
import {
  isPlasticBagProduct,
  packagingBagBreakdown,
  LARGE_BAG_BARCODE,
  SMALL_BAG_BARCODE,
} from "@/lib/plasticBags";
import {
  saleTypeFromCustomerTier,
  supervisorBanner,
  type SaleType,
} from "@/lib/saleTier";
import {
  canConfirmPayments,
  changeAmount,
  coveredAmount,
  fillLastPaymentRemainder,
  nextPaymentLine,
  remainingAmount,
  toSalePayments,
  type PaymentLine,
  type PaymentMethod,
} from "@/lib/splitPayments";
import { buildSaleConfirmationSummary, type SaleConfirmationSummary } from "@/lib/saleConfirmation";
import {
  applyDraftQuantity,
  beginSaleItemEdit,
  cancelSaleItemEdit,
  clampSaleItemsSelection,
  committedQuantityFromInput,
  createSaleItemsListState,
  moveSaleItemsSelection,
  newestFirstItems,
  openSaleItemsList,
  replaceDefaultQuantityOnDigit,
  rescaleSaleItemTotal,
  saleTypeLabel,
  type SaleItemsListState,
} from "@/lib/ventasCart";

type Product = {
  id: string;
  name: string;
  price: number;
  stock: number;
  salePercentage: number;
  wholesaleSalePercentage: number;
  specialSalePercentage: number;
  iva: number;
  internalProductCode: number;
  barcode?: string;
  consumptionTaxPercentage?: number;
  ibuaPercentage?: number;
  icuiPercentage?: number;
  volumeMl?: number;
  sugarGramsPer100Ml?: number;
  isIncbExempt?: boolean;
};

type TaxConfig = {
  incbRate: number;
  uvtValue: number;
  ibuaLowRatePer100Ml: number;
  ibuaHighRatePer100Ml: number;
  issuerIsIvaResponsible?: boolean;
};

type Customer = {
  id: string;
  name: string;
  email: string;
  identificationType: "CC" | "NIT";
  identificationNumber: string;
  priceTier?: "Detal" | "Mayor" | "Especial";
};

type SaleItem = {
  productId: string;
  productName: string;
  quantity: number;
  unitValue: number;
  discount: number;
  total: number;
};

type Sale = {
  id: string;
  createdAt: string;
  grandTotal: number;
  requestedDocumentType: string;
  items: SaleItem[];
};

type ElectronicDocument = {
  id: string;
  numeroDocumento: string;
  tipoDocumento: number;
  estado: number;
  saleId?: string;
  requestedDocumentType?: string;
};

const DEFAULT_INCB_RATE = 73;
const DEFAULT_IBUA_LOW = 42;
const DEFAULT_IBUA_HIGH = 73;
const REQUESTED_DOCUMENT_TYPE = "FEV";

function roundMoney(value: number) {
  return Math.round(value * 100) / 100;
}

function resolveMargin(product: Product, saleType: SaleType) {
  if (saleType === "especial" && product.specialSalePercentage > 0) {
    return product.specialSalePercentage;
  }
  if (saleType === "mayor" && product.wholesaleSalePercentage > 0) {
    return product.wholesaleSalePercentage;
  }
  return product.salePercentage || 0;
}

function resolveIbuaRate(sugarGramsPer100Ml: number, lowRate: number, highRate: number) {
  if (sugarGramsPer100Ml < 5) return 0;
  if (sugarGramsPer100Ml < 9) return lowRate;
  return highRate;
}

function calculateLine(
  product: Product,
  quantity: number,
  saleType: SaleType,
  discount: number,
  ibuaLowRate: number,
  ibuaHighRate: number
) {
  const margin = isPlasticBagProduct(product) ? 0 : resolveMargin(product, saleType);
  const unitPrice = roundMoney(product.price * (1 + margin / 100));
  const subtotal = roundMoney(unitPrice * quantity - discount);
  const iva = roundMoney(subtotal * ((product.iva ?? 19) / 100));
  const inc = roundMoney(subtotal * ((product.consumptionTaxPercentage ?? 0) / 100));
  const ibuaRate = resolveIbuaRate(product.sugarGramsPer100Ml ?? 0, ibuaLowRate, ibuaHighRate);
  const ibua = roundMoney(((product.volumeMl ?? 0) * quantity * ibuaRate) / 100);
  const icui = roundMoney(subtotal * ((product.icuiPercentage ?? 0) / 100));
  return {
    unitPrice,
    subtotal,
    total: roundMoney(subtotal + iva + inc + ibua + icui),
  };
}

export default function VentasPage() {
  const { user } = useAuth();
  const [items, setItems] = useState<SaleItem[]>([]);

  const [productName, setProductName] = useState("");
  const [quantity, setQuantity] = useState("");
  const [isDefaultQuantity, setIsDefaultQuantity] = useState(false);
  const [unitValue, setUnitValue] = useState(0);
  const [total, setTotal] = useState(0);
  const [paymentLines, setPaymentLines] = useState<PaymentLine[]>([
    { id: "pay-1", method: "efectivo", amount: "" },
  ]);
  const [lastPaymentOverridden, setLastPaymentOverridden] = useState(false);
  const [saleConfirmation, setSaleConfirmation] = useState<SaleConfirmationSummary | null>(null);
  const [incbRate, setIncbRate] = useState(DEFAULT_INCB_RATE);
  const [ibuaLowRate, setIbuaLowRate] = useState(DEFAULT_IBUA_LOW);
  const [ibuaHighRate, setIbuaHighRate] = useState(DEFAULT_IBUA_HIGH);
  const [smallBagQty, setSmallBagQty] = useState("0");
  const [largeBagQty, setLargeBagQty] = useState("0");
  const [issuerIsIvaResponsible, setIssuerIsIvaResponsible] = useState(true);
  const [smallBag, setSmallBag] = useState<Product | null>(null);
  const [largeBag, setLargeBag] = useState<Product | null>(null);
  const [identificationType, setIdentificationType] = useState<'CC' | 'NIT'>('CC');
  const [identificationNumber, setIdentificationNumber] = useState('');
  const [customerName, setCustomerName] = useState('');
  const [customerEmail, setCustomerEmail] = useState('');
  const [selectedCustomer, setSelectedCustomer] = useState<Customer | null>(null);
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [customerSearch, setCustomerSearch] = useState("");
  const [selectedCustomerIndex, setSelectedCustomerIndex] = useState(-1);
  const [isCustomerModalOpen, setIsCustomerModalOpen] = useState(false);
  const [customerLookupNotice, setCustomerLookupNotice] = useState("");
  const [electronicDocument, setElectronicDocument] = useState<ElectronicDocument | null>(null);
  const [lastSaleId, setLastSaleId] = useState<string | null>(null);
  const [selectedProduct, setSelectedProduct] = useState<Product | null>(null);
  const [products, setProducts] = useState<Product[]>([]);
  const [isProductModalOpen, setIsProductModalOpen] = useState(false);
  const [isCheckoutModalOpen, setIsCheckoutModalOpen] = useState(false);
  const [isSaleItemsModalOpen, setIsSaleItemsModalOpen] = useState(false);
  const [saleItemsList, setSaleItemsList] = useState<SaleItemsListState>(createSaleItemsListState);
  const [productSearch, setProductSearch] = useState("");
  const [selectedProductIndex, setSelectedProductIndex] = useState(-1);
  const [codeMatches, setCodeMatches] = useState<Product[]>([]);
  const [isCodeMatchModalOpen, setIsCodeMatchModalOpen] = useState(false);
  const [selectedCodeMatchIndex, setSelectedCodeMatchIndex] = useState(0);

  const [error, setError] = useState("");
  const saleType: SaleType = saleTypeFromCustomerTier(selectedCustomer?.priceTier);

  const quantityInputRef = useRef<HTMLInputElement>(null);
  const quantityLiveRef = useRef(quantity);
  const saleConfirmationRef = useRef<HTMLDivElement>(null);
  const productInputRef = useRef<HTMLInputElement>(null);
  const searchInputRef = useRef<HTMLInputElement>(null);
  const identificationInputRef = useRef<HTMLInputElement>(null);
  const customerInputRef = useRef<HTMLInputElement>(null);
  const customerSearchInputRef = useRef<HTMLInputElement>(null);
  const checkoutConfirmRef = useRef<HTMLButtonElement>(null);
  const smallBagInputRef = useRef<HTMLInputElement>(null);
  const handleCreateSaleRef = useRef<() => void>(() => {});
  const confirmSaleRef = useRef<() => void>(() => {});
  const isCheckoutModalOpenRef = useRef(false);
  const codeMatchModalRef = useRef<HTMLDivElement>(null);
  const saleItemsModalRef = useRef<HTMLDivElement>(null);
  const saleItemRowRefs = useRef<Array<HTMLDivElement | null>>([]);
  const saleItemQtyRef = useRef<HTMLInputElement>(null);
  const saleItemsListRef = useRef(saleItemsList);
  const itemsRef = useRef(items);
  const openSaleItemsModalRef = useRef<() => void>(() => {});
  const closeSaleItemsModalRef = useRef<() => void>(() => {});
  saleItemsListRef.current = saleItemsList;
  itemsRef.current = items;
  quantityLiveRef.current = quantity;

  useModalKeyboard({
    isOpen: isProductModalOpen,
    onClose: () => {
      setIsProductModalOpen(false);
      setProductSearch("");
      setSelectedProductIndex(-1);
    },
    returnFocusRef: productInputRef,
  });

  useModalKeyboard({
    isOpen: isCodeMatchModalOpen,
    onClose: () => {
      setIsCodeMatchModalOpen(false);
      setCodeMatches([]);
      setSelectedCodeMatchIndex(0);
    },
    returnFocusRef: productInputRef,
  });

  useModalKeyboard({
    isOpen: isCustomerModalOpen,
    onClose: () => {
      setIsCustomerModalOpen(false);
      setSelectedCustomerIndex(-1);
    },
    returnFocusRef: customerInputRef,
  });

  useModalKeyboard({
    isOpen: isCheckoutModalOpen,
    onClose: () => setIsCheckoutModalOpen(false),
    returnFocusRef: productInputRef,
  });

  useModalKeyboard({
    isOpen: Boolean(saleConfirmation),
    onClose: () => startNextSale(),
    returnFocusRef: productInputRef,
  });


  useEffect(() => {
    if (isProductModalOpen) {
      searchInputRef.current?.focus();
      loadProducts(productSearch).catch(() => { });
    }
  }, [isProductModalOpen, productSearch]);

  useEffect(() => {
    if (isCustomerModalOpen) {
      setTimeout(() => customerSearchInputRef.current?.focus(), 0);
      void searchCustomers(customerSearch);
    }
  }, [isCustomerModalOpen, customerSearch]);

  useEffect(() => {
    isCheckoutModalOpenRef.current = isCheckoutModalOpen;
    if (!isCheckoutModalOpen) {
      return;
    }
    setTimeout(() => {
      const input = smallBagInputRef.current;
      input?.focus();
      input?.select();
    }, 0);
  }, [isCheckoutModalOpen]);

  useEffect(() => {
    if (!selectedProduct) {
      setUnitValue(0);
      setTotal(0);
      return;
    }

    const qty = Number(quantity);
    if (!qty || qty <= 0) {
      setUnitValue(0);
      setTotal(0);
      return;
    }

    const calculation = calculateLine(selectedProduct, qty, saleType, 0, ibuaLowRate, ibuaHighRate);
    setUnitValue(calculation.unitPrice);
    setTotal(calculation.total);
  }, [quantity, selectedProduct, saleType, ibuaLowRate, ibuaHighRate]);

  const attachStock = async (catalogProducts: Product[]) => {
    try {
      const stocks = await apiRequest<Array<{ productId: string; quantity: number }>>(
        "/api/inventory/stocks",
        undefined,
        user.token
      );
      const stockByProduct = new Map(stocks.map((stock) => [stock.productId, stock.quantity]));
      return catalogProducts.map((product) => ({
        ...product,
        stock: stockByProduct.get(product.id) ?? product.stock ?? 0,
      }));
    } catch {
      return catalogProducts.map((product) => ({
        ...product,
        stock: product.stock ?? 0,
      }));
    }
  };

  const openNameSearch = (term: string) => {
    setProductSearch(term);
    setIsProductModalOpen(true);
  };

  const handleSearchKeyDown = (e: React.KeyboardEvent) => {
    if (e.key !== "Enter" || e.altKey) {
      return;
    }

    e.preventDefault();
    const term = productName.trim();
    if (!term) {
      openNameSearch("");
      return;
    }

    void (async () => {
      try {
        const matches = await apiRequest<Product[]>(
          `/api/catalog/products/by-code?code=${encodeURIComponent(term)}`,
          undefined,
          user.token
        );
        const exactMatches = uniqueProductsById(exactProductCodeMatches(matches, term));
        const withStock = await attachStock(exactMatches);
        const action = resolveExactCodeLookup(withStock);
        if (action === "select") {
          handleSelectProduct(withStock[0]);
          return;
        }
        if (action === "choose") {
          setIsProductModalOpen(false);
          setCodeMatches(withStock);
          setSelectedCodeMatchIndex(0);
          setIsCodeMatchModalOpen(true);
          return;
        }
      } catch {
        // Si la búsqueda exacta por código falla, se intenta el listado y luego el nombre.
      }

      try {
        const searched = await apiRequest<Product[]>(
          `/api/catalog/products?search=${encodeURIComponent(term)}`,
          undefined,
          user.token
        );
        const exactFromSearch = uniqueProductsById(exactProductCodeMatches(searched, term));
        const withStock = await attachStock(exactFromSearch);
        const action = resolveExactCodeLookup(withStock);
        if (action === "select") {
          handleSelectProduct(withStock[0]);
          return;
        }
        if (action === "choose") {
          setIsProductModalOpen(false);
          setCodeMatches(withStock);
          setSelectedCodeMatchIndex(0);
          setIsCodeMatchModalOpen(true);
          return;
        }
      } catch {
        // Conserva la búsqueda por nombre si tampoco hay coincidencia exacta.
      }

      openNameSearch(term);
    })();
  };

  const focusProductField = () => {
    setTimeout(() => productInputRef.current?.focus(), 0);
  };

  const focusQuantityField = () => {
    setTimeout(() => {
      const input = quantityInputRef.current;
      input?.focus();
      input?.select();
    }, 0);
  };

  const applyCustomer = (customer: Customer) => {
    setSelectedCustomer(customer);
    setCustomerName(customer.name);
    setCustomerEmail(customer.email);
    setIdentificationType(customer.identificationType);
    setIdentificationNumber(normalizeIdentification(customer.identificationNumber));
    setCustomerLookupNotice(`Cliente ${customer.name} · tarifa ${saleTypeFromCustomerTier(customer.priceTier).toUpperCase()}`);
    setIsCustomerModalOpen(false);
    setSelectedCustomerIndex(-1);
    focusProductField();
  };

  const handleSelectProduct = (product: Product) => {
    setSelectedProduct(product);
    setProductName(product.name);
    setQuantity("1");
    setIsDefaultQuantity(true);
    setIsProductModalOpen(false);
    setIsCodeMatchModalOpen(false);
    setCodeMatches([]);
    setSelectedCodeMatchIndex(0);
    focusQuantityField();
  };

  const smallQty = Math.max(0, Number(smallBagQty) || 0);
  const largeQty = Math.max(0, Number(largeBagQty) || 0);
  const bagCount = smallQty + largeQty;
  const saleHasNonBagProduct = items.some((item) => !isPlasticBagProduct({ name: item.productName }));
  const smallBagBreakdown = smallBag
    ? packagingBagBreakdown({
        unitPrice: smallBag.price,
        quantity: smallQty,
        ivaRate: smallBag.iva ?? 19,
        incbRate,
        isPackagingBag: true,
        isIncbExempt: Boolean(smallBag.isIncbExempt),
        issuerIsIvaResponsible,
        saleHasNonBagProduct,
      })
    : { subtotal: 0, iva: 0, incb: 0, total: 0 };
  const largeBagBreakdown = largeBag
    ? packagingBagBreakdown({
        unitPrice: largeBag.price,
        quantity: largeQty,
        ivaRate: largeBag.iva ?? 19,
        incbRate,
        isPackagingBag: true,
        isIncbExempt: Boolean(largeBag.isIncbExempt),
        issuerIsIvaResponsible,
        saleHasNonBagProduct,
      })
    : { subtotal: 0, iva: 0, incb: 0, total: 0 };
  const bagsTotal = smallBagBreakdown.total + largeBagBreakdown.total;
  const itemsTotal = items.reduce((sum, item) => sum + item.total, 0);
  const itemsSubtotal = items.reduce((sum, item) => sum + item.unitValue * item.quantity, 0);
  const grandTotal = itemsTotal + bagsTotal;
  const taxesTotal = roundMoney(grandTotal - itemsSubtotal - (smallBag ? smallBag.price * smallQty : 0) - (largeBag ? largeBag.price * largeQty : 0));

  const paidTotal = coveredAmount(paymentLines);
  const missingTotal = remainingAmount(grandTotal, paymentLines);
  const cashChange = changeAmount(grandTotal, paymentLines);
  const banner = supervisorBanner(saleType);

  useEffect(() => {
    if (!isCheckoutModalOpen) {
      return;
    }
    setLastPaymentOverridden(false);
    setPaymentLines((prev) =>
      prev.length === 1
        ? [{ ...prev[0], amount: grandTotal.toFixed(2) }]
        : fillLastPaymentRemainder(prev, grandTotal, false)
    );
  }, [grandTotal, isCheckoutModalOpen]);

  useEffect(() => {
    if (!isCheckoutModalOpen || paymentLines.length < 2) {
      return;
    }
    setPaymentLines((prev) => fillLastPaymentRemainder(prev, grandTotal, lastPaymentOverridden));
  }, [grandTotal, isCheckoutModalOpen, lastPaymentOverridden, paymentLines.length]);
  const moduleClass = saleType === "mayor"
    ? "sales-module sales-module-mayor"
    : saleType === "especial"
      ? "sales-module sales-module-especial"
      : "sales-module";

  useEffect(() => {
    apiRequest<TaxConfig>("/api/sales/tax-config", undefined, user.token)
      .then((config) => {
        if (config.incbRate > 0) setIncbRate(config.incbRate);
        if (config.ibuaLowRatePer100Ml > 0) setIbuaLowRate(config.ibuaLowRatePer100Ml);
        if (config.ibuaHighRatePer100Ml > 0) setIbuaHighRate(config.ibuaHighRatePer100Ml);
        if (typeof config.issuerIsIvaResponsible === "boolean") {
          setIssuerIsIvaResponsible(config.issuerIsIvaResponsible);
        }
      })
      .catch(() => {
        setIncbRate(DEFAULT_INCB_RATE);
      });
  }, [user.token]);

  useEffect(() => {
    apiRequest<Product[]>("/api/catalog/products?search=BOLSA", undefined, user.token)
      .then((data) => {
        setSmallBag(data.find((product) => (product.barcode ?? "").toUpperCase() === SMALL_BAG_BARCODE) ?? data.find((product) => product.internalProductCode === 90001) ?? null);
        setLargeBag(data.find((product) => (product.barcode ?? "").toUpperCase() === LARGE_BAG_BARCODE) ?? data.find((product) => product.internalProductCode === 90002) ?? null);
      })
      .catch(() => {
        setSmallBag(null);
        setLargeBag(null);
      });
  }, [user.token]);

  const loadProducts = async (search?: string) => {
    const query = search ? `?search=${encodeURIComponent(search)}` : "";
    const data = await apiRequest<Product[]>(
      `/api/catalog/products${query}`,
      undefined,
      user.token
    );
    setProducts(await attachStock(data));
  };

  const addItem = (quantityOverride?: string) => {
    const committedQuantity = committedQuantityFromInput(
      quantityOverride ?? quantityLiveRef.current ?? quantityInputRef.current?.value,
      quantity
    );
    if (!selectedProduct || !committedQuantity || Number(committedQuantity) <= 0) {
      return;
    }

    const calculation = calculateLine(
      selectedProduct,
      Number(committedQuantity),
      saleType,
      0,
      ibuaLowRate,
      ibuaHighRate
    );

    setItems((prev) => [
      ...prev,
      {
        productId: selectedProduct.id,
        productName: selectedProduct.name,
        quantity: Number(committedQuantity),
        unitValue: calculation.unitPrice,
        discount: 0,
        total: calculation.total,
      },
    ]);

    setProductName("");
    setQuantity("");
    setIsDefaultQuantity(false);
    setSelectedProduct(null);
    setUnitValue(0);
    setTotal(0);
    setTimeout(() => productInputRef.current?.focus(), 0);
  };

  const handleQuantityKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
    const overwritten = replaceDefaultQuantityOnDigit(isDefaultQuantity, e.key);
    if (overwritten !== null) {
      e.preventDefault();
      quantityLiveRef.current = overwritten;
      setQuantity(overwritten);
      setIsDefaultQuantity(false);
      requestAnimationFrame(() => {
        const input = quantityInputRef.current;
        if (!input) {
          return;
        }
        const caret = overwritten.length;
        input.setSelectionRange(caret, caret);
      });
      return;
    }

    if ((e.key === "Enter" || e.key === "Tab") && !e.altKey) {
      e.preventDefault();
      addItem(quantityLiveRef.current || e.currentTarget.value);
    }
  };

  const clearMatchedCustomer = () => {
    setSelectedCustomer(null);
    setCustomerName("");
    setCustomerEmail("");
  };

  const lookupCustomerByIdentification = async () => {
    const normalized = normalizeIdentification(identificationNumber);
    setCustomerLookupNotice("");
    setError("");
    if (!normalized) {
      clearMatchedCustomer();
      setCustomerLookupNotice("Sin identificación: la venta queda a consumidor final 222222222222 y tarifa Detal.");
      return;
    }

    try {
      const customer = await apiRequest<Customer>(
        `/api/customers/by-identification?number=${encodeURIComponent(normalized)}`,
        undefined,
        user.token
      );
      if (customer?.id && customer.name) {
        applyCustomer(customer);
        return;
      }
    } catch {
      // Continúa con el buscador normalizado por si el NIT llegó con DV o separadores.
    }

    try {
      const matches = await apiRequest<Customer[]>(
        `/api/customers?search=${encodeURIComponent(identificationNumber.trim() || normalized)}`,
        undefined,
        user.token
      );
      const exact = matches.find((item) =>
        identificationsMatch(item.identificationNumber, identificationNumber)
      );
      if (exact?.id && exact.name) {
        applyCustomer(exact);
        return;
      }
    } catch {
      // El aviso de no encontrado se muestra abajo.
    }

    clearMatchedCustomer();
    setCustomerLookupNotice(`No se encontró un cliente con identificación exacta ${normalized}. El carrito se conserva.`);
  };

  const openCustomerSearch = () => {
    setCustomerSearch(customerName);
    setSelectedCustomerIndex(-1);
    setIsCustomerModalOpen(true);
  };

  const saleItemsPayload = useMemo(() => {
    const payload = items.map((item) => ({
      productId: item.productId,
      quantity: item.quantity,
      discount: item.discount,
      isPackagingBag: false,
    }));
    if (smallBag && smallQty > 0) {
      payload.push({ productId: smallBag.id, quantity: smallQty, discount: 0, isPackagingBag: true });
    }
    if (largeBag && largeQty > 0) {
      payload.push({ productId: largeBag.id, quantity: largeQty, discount: 0, isPackagingBag: true });
    }
    return payload;
  }, [items, smallBag, largeBag, smallQty, largeQty]);

  const currentGrandTotal = () => {
    const liveItems = itemsRef.current;
    const liveItemsTotal = liveItems.reduce((sum, item) => sum + item.total, 0);
    return liveItemsTotal + bagsTotal;
  };

  const handleCreateSale = () => {
    if (itemsRef.current.length === 0) return;
    const liveTotal = currentGrandTotal();
    setError("");
    setLastPaymentOverridden(false);
    setPaymentLines([{ id: "pay-1", method: "efectivo", amount: liveTotal.toFixed(2) }]);
    setIsCheckoutModalOpen(true);
  };
  handleCreateSaleRef.current = handleCreateSale;

  const confirmSale = async () => {
    const liveItems = itemsRef.current;
    const liveGrandTotal = liveItems.reduce((sum, item) => sum + item.total, 0) + bagsTotal;
    const livePayload = liveItems.map((item) => ({
      productId: item.productId,
      quantity: item.quantity,
      discount: item.discount,
      isPackagingBag: false,
    }));
    if (smallBag && smallQty > 0) {
      livePayload.push({ productId: smallBag.id, quantity: smallQty, discount: 0, isPackagingBag: true });
    }
    if (largeBag && largeQty > 0) {
      livePayload.push({ productId: largeBag.id, quantity: largeQty, discount: 0, isPackagingBag: true });
    }
    const livePayments =
      paymentLines.length === 1
        ? [{ ...paymentLines[0], amount: liveGrandTotal.toFixed(2) }]
        : fillLastPaymentRemainder(paymentLines, liveGrandTotal, lastPaymentOverridden);

    if (!canConfirmPayments(liveGrandTotal, livePayments, identificationNumber)) {
      if (livePayments.some((line) => line.method === "credito")) {
        setError("Debes ingresar la identificación (CC/NIT) para venta a crédito.");
      }
      return;
    }
    setError("");
    try {
      const sale = await apiRequest<Sale>(
        "/api/sales",
        {
          method: "POST",
          body: JSON.stringify({
            items: livePayload,
            paymentMethod: livePayments[0]?.method === "datafono" ? "tarjeta_debito" : livePayments[0]?.method ?? "efectivo",
            paymentMeans: livePayments[0]?.method === "datafono" ? "tarjeta_debito" : livePayments[0]?.method ?? "efectivo",
            paymentForm: livePayments.some((line) => line.method === "credito") ? "2" : "1",
            payments: toSalePayments(livePayments),
            totalAmount: liveGrandTotal,
            requestedDocumentType: REQUESTED_DOCUMENT_TYPE,
            saleType,
            plasticBagCount: bagCount,
            clienteId: selectedCustomer?.id ?? null,
            customerIdentificationType: identificationNumber.trim() ? identificationType : "CC",
            customerIdentification: identificationNumber.trim() || "222222222222",
            customerName: customerName.trim() || (identificationNumber.trim() ? identificationNumber.trim() : "CONSUMIDOR FINAL"),
            customerEmail: customerEmail.trim() || "consumidorfinal@example.com"
          }),
        },
        user.token
      );
      const paidAmount = coveredAmount(livePayments);
      const changeDue = changeAmount(liveGrandTotal, livePayments);
      setLastSaleId(sale.id);
      setElectronicDocument(null);
      const document = await pollElectronicDocument(sale.id);
      setSaleConfirmation(
        buildSaleConfirmationSummary({
          saleId: sale.id,
          grandTotal: liveGrandTotal,
          paidAmount,
          changeAmount: changeDue,
          documentId: document?.id ?? null,
        })
      );
      setItems([]);
      setIsCheckoutModalOpen(false);
      setLastPaymentOverridden(false);
      setPaymentLines([{ id: "pay-1", method: "efectivo", amount: "" }]);
      setIdentificationNumber("");
      setCustomerName("");
      setCustomerEmail("");
      setSelectedCustomer(null);
      setSmallBagQty("0");
      setLargeBagQty("0");
      setCustomerLookupNotice("");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error creando venta");
    }
  };
  confirmSaleRef.current = () => {
    void confirmSale();
  };

  const pollElectronicDocument = async (saleId: string) => {
    for (let attempt = 0; attempt < 16; attempt += 1) {
      try {
        const lookup = await lookupElectronicDocumentBySale<ElectronicDocument>(saleId, user.token);
        if (lookup.status === "ready") {
          setElectronicDocument(lookup.document);
          return lookup.document;
        }
      } catch {
        // Un fallo transitorio no debe cortar la espera del documento.
      }
      await new Promise((resolve) => setTimeout(resolve, 750));
    }
    return null;
  };

  const startNextSale = () => {
    setSaleConfirmation(null);
    setLastSaleId(null);
    setElectronicDocument(null);
    setError("");
    focusProductField();
  };

  const searchCustomers = async (term: string) => {
    const query = term ? `?search=${encodeURIComponent(term)}` : "";
    const data = await apiRequest<Customer[]>(
      `/api/customers${query}`,
      undefined,
      user.token
    );
    setCustomers(data);
  };

  const displayedItems = newestFirstItems(items);
  const anyBlockingModalOpen =
    isProductModalOpen || isCustomerModalOpen || isCheckoutModalOpen || isCodeMatchModalOpen || Boolean(saleConfirmation);

  const closeSaleItemsModal = () => {
    setIsSaleItemsModalOpen(false);
    setSaleItemsList(createSaleItemsListState());
    focusProductField();
  };

  const openSaleItemsModal = () => {
    if (anyBlockingModalOpen) {
      return;
    }
    setSaleItemsList(openSaleItemsList(items.length));
    setIsSaleItemsModalOpen(true);
  };
  openSaleItemsModalRef.current = openSaleItemsModal;
  closeSaleItemsModalRef.current = closeSaleItemsModal;

  const updateCartItemQuantity = (originalIndex: number, nextQuantity: number) => {
    setItems((prev) =>
      prev.map((item, index) =>
        index === originalIndex
          ? { ...item, quantity: nextQuantity, total: rescaleSaleItemTotal(item, nextQuantity) }
          : item
      )
    );
  };

  const removeCartItem = (originalIndex: number) => {
    setItems((prev) => {
      const next = prev.filter((_, index) => index !== originalIndex);
      setSaleItemsList((list) => ({
        ...cancelSaleItemEdit(list),
        selectedIndex: clampSaleItemsSelection(list.selectedIndex, next.length),
      }));
      return next;
    });
  };

  const commitSaleItemEdit = () => {
    const currentItems = itemsRef.current;
    const listState = saleItemsListRef.current;
    const displayed = newestFirstItems(currentItems);
    const selected = displayed[listState.selectedIndex];
    if (!selected) {
      setSaleItemsList(cancelSaleItemEdit(listState));
      return;
    }

    const result = applyDraftQuantity(listState.draftQuantity);
    if (result.action === "invalid") {
      return;
    }

    if (result.action === "remove") {
      removeCartItem(selected.originalIndex);
      return;
    }

    updateCartItemQuantity(selected.originalIndex, result.quantity);
    itemsRef.current = currentItems.map((item, index) =>
      index === selected.originalIndex
        ? { ...item, quantity: result.quantity, total: rescaleSaleItemTotal(item, result.quantity) }
        : item
    );
    setSaleItemsList(cancelSaleItemEdit(listState));
  };

  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      if (
        event.altKey &&
        !event.ctrlKey &&
        !event.metaKey &&
        (event.key.toLowerCase() === "v" || event.code === "KeyV")
      ) {
        event.preventDefault();
        event.stopPropagation();
        if (isSaleItemsModalOpen) {
          return;
        }
        openSaleItemsModalRef.current();
      }
    }

    window.addEventListener("keydown", onKeyDown, true);
    return () => window.removeEventListener("keydown", onKeyDown, true);
  }, [isSaleItemsModalOpen]);

  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      if (!isRegisterSaleShortcut(event)) {
        return;
      }

      event.preventDefault();
      event.stopPropagation();
      if (isCheckoutModalOpenRef.current) {
        confirmSaleRef.current();
        return;
      }
      handleCreateSaleRef.current();
    }

    window.addEventListener("keydown", onKeyDown, true);
    return () => window.removeEventListener("keydown", onKeyDown, true);
  }, []);

  useEffect(() => {
    if (!saleConfirmation) {
      return;
    }

    setTimeout(() => saleConfirmationRef.current?.focus(), 0);

    function onKeyDown(event: KeyboardEvent) {
      if (event.key === "Enter" || event.key === "Escape") {
        event.preventDefault();
        event.stopPropagation();
        startNextSale();
      }
    }

    window.addEventListener("keydown", onKeyDown, true);
    return () => window.removeEventListener("keydown", onKeyDown, true);
  }, [saleConfirmation]);

  useEffect(() => {
    if (!isSaleItemsModalOpen) {
      return;
    }

    setTimeout(() => saleItemsModalRef.current?.focus(), 0);

    function onKeyDown(event: KeyboardEvent) {
      const listState = saleItemsListRef.current;
      const currentItems = itemsRef.current;
      const displayed = newestFirstItems(currentItems);

      if (event.key === "Escape") {
        event.preventDefault();
        event.stopPropagation();
        if (listState.editing) {
          setSaleItemsList(cancelSaleItemEdit(listState));
          setTimeout(() => saleItemsModalRef.current?.focus(), 0);
          return;
        }
        closeSaleItemsModalRef.current();
        return;
      }

      if (listState.editing) {
        if (event.key === "Delete" && event.target !== saleItemQtyRef.current) {
          event.preventDefault();
          const selected = displayed[listState.selectedIndex];
          if (selected) {
            removeCartItem(selected.originalIndex);
          }
        }
        return;
      }

      if (["ArrowDown", "ArrowUp", "Home", "End"].includes(event.key)) {
        event.preventDefault();
        setSaleItemsList((prev) => moveSaleItemsSelection(prev, event.key, currentItems.length));
        return;
      }

      if (event.key === "Enter") {
        event.preventDefault();
        const selected = displayed[listState.selectedIndex];
        if (selected) {
          setSaleItemsList(beginSaleItemEdit(listState, selected.item.quantity));
        }
        return;
      }

      if (event.key === "Delete") {
        event.preventDefault();
        const selected = displayed[listState.selectedIndex];
        if (selected) {
          removeCartItem(selected.originalIndex);
        }
      }
    }

    document.addEventListener("keydown", onKeyDown, true);
    return () => document.removeEventListener("keydown", onKeyDown, true);
  }, [isSaleItemsModalOpen]);

  useEffect(() => {
    if (!isSaleItemsModalOpen || saleItemsList.editing) {
      return;
    }
    saleItemRowRefs.current[saleItemsList.selectedIndex]?.scrollIntoView({
      block: "nearest",
    });
  }, [isSaleItemsModalOpen, saleItemsList.editing, saleItemsList.selectedIndex]);

  useEffect(() => {
    if (!isSaleItemsModalOpen || !saleItemsList.editing) {
      return;
    }
    setTimeout(() => {
      saleItemQtyRef.current?.focus();
      saleItemQtyRef.current?.select();
    }, 0);
  }, [isSaleItemsModalOpen, saleItemsList.editing, saleItemsList.selectedIndex]);

  useEffect(() => {
    if (!isCodeMatchModalOpen) {
      return;
    }
    setTimeout(() => codeMatchModalRef.current?.focus(), 0);
  }, [isCodeMatchModalOpen]);

  useEffect(() => {
    if (!isSaleItemsModalOpen) {
      return;
    }
    setSaleItemsList((prev) => ({
      ...prev,
      selectedIndex: clampSaleItemsSelection(prev.selectedIndex, items.length),
      editing: items.length === 0 ? false : prev.editing,
    }));
  }, [isSaleItemsModalOpen, items.length]);

  return (
    <Protected module="ventas">
      <div className={`space-y-6 relative ${moduleClass}`}>
        {banner && (
          <div className={`sales-supervisor-banner ${saleType === "mayor" ? "sales-supervisor-banner-mayor" : "sales-supervisor-banner-especial"}`}>
            {banner}
          </div>
        )}
        <header className="page-header">
          <h2 className="text-xl font-semibold text-slate-900">Ventas</h2>
        </header>

        <div className="dev-block-container rounded-xl bg-white p-4 shadow-sm">
          <DevBlockHeader label="lima" />
          <h3 className="text-sm font-semibold text-zinc-700">
            Crear nueva venta
          </h3>

          <div className="mt-4 flex flex-col gap-4">
            <div className="flex w-full flex-col items-stretch justify-between gap-4 lg:flex-row lg:items-end">
              <div className="grid w-full gap-4 md:grid-cols-2">
                <div>
                  <label className="mb-1 block text-xs font-medium text-zinc-500">
                    Tipo de venta
                  </label>
                  <span
                    className={`sales-type-badge ${saleType === "mayor" ? "sales-type-badge-mayor" : saleType === "especial" ? "sales-type-badge-especial" : ""}`}
                    aria-readonly="true"
                    aria-label={`Tipo de venta ${saleTypeLabel(saleType)}`}
                    role="status"
                  >
                    {saleTypeLabel(saleType)}
                  </span>
                </div>
                <div className="flex flex-col items-end justify-end">
                  <span className="text-xs font-medium uppercase text-slate-600 tracking-wider">Total Venta</span>
                  <span className="tabular-nums text-3xl font-bold text-slate-900">
                    ${grandTotal.toLocaleString('es-CO', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                  </span>
                </div>
              </div>
            </div>

            <div className="grid gap-3 md:grid-cols-2">
              <div>
                <label className="mb-1 block text-xs font-medium text-zinc-500">
                  Identificación
                </label>
                <input
                  ref={identificationInputRef}
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                  placeholder="Cédula o NIT sin dígito de verificación (Enter)"
                  value={identificationNumber}
                  onChange={(e) => {
                    const next = e.target.value;
                    setIdentificationNumber(next);
                    if (
                      selectedCustomer &&
                      normalizeIdentification(next) !==
                        normalizeIdentification(selectedCustomer.identificationNumber)
                    ) {
                      clearMatchedCustomer();
                      setCustomerLookupNotice("");
                    }
                  }}
                  onKeyDown={(e) => {
                    if (e.key === "Enter" && !e.altKey) {
                      e.preventDefault();
                      void lookupCustomerByIdentification();
                    }
                  }}
                />
              </div>
              <div>
                <label className="mb-1 block text-xs font-medium text-zinc-500">
                  Cliente
                </label>
                <input
                  ref={customerInputRef}
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                  placeholder="Consumidor Final (Enter para buscar cliente)"
                  value={customerName}
                  onChange={(e) => setCustomerName(e.target.value)}
                  onKeyDown={(e) => {
                    if (e.key === "Enter" && !e.altKey) {
                      e.preventDefault();
                      openCustomerSearch();
                    }
                  }}
                />
              </div>
            </div>
            {customerLookupNotice && (
              <p className="text-sm font-medium text-slate-800">{customerLookupNotice}</p>
            )}

            <ResizableInputGroup
              columns={[
                {
                  id: "product",
                  label: "Producto",
                  initialWidth: 650,
                  content: (
                    <input
                      ref={productInputRef}
                      data-page-search
                      className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                      placeholder="Buscar (Enter)"
                      value={productName}
                      onChange={(e) => setProductName(e.target.value)}
                      onKeyDown={handleSearchKeyDown}
                    />
                  ),
                },
                {
                  id: "qty",
                  label: "Cantidad",
                  initialWidth: 100,
                  content: (
                    <input
                      ref={quantityInputRef}
                      className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                      placeholder="0"
                      type="text"
                      inputMode="decimal"
                      value={quantity}
                      onChange={(e) => {
                        setIsDefaultQuantity(false);
                        quantityLiveRef.current = e.target.value;
                        setQuantity(e.target.value);
                      }}
                      onFocus={(e) => e.currentTarget.select()}
                      onKeyDown={handleQuantityKeyDown}
                    />
                  ),
                },
                {
                  id: "unit",
                  label: "Valor Unitario",
                  initialWidth: 140,
                  content: (
                    <input
                      className="w-full rounded-md border border-zinc-200 bg-zinc-50 px-3 py-2 text-sm text-zinc-500 cursor-not-allowed"
                      value={unitValue ? unitValue.toFixed(2) : ""}
                      readOnly
                      tabIndex={-1}
                    />
                  ),
                },
                {
                  id: "total",
                  label: "Total",
                  initialWidth: 140,
                  content: (
                    <input
                      className="w-full rounded-md border border-zinc-200 bg-zinc-50 px-3 py-2 text-sm text-zinc-500 cursor-not-allowed"
                      value={total ? total.toFixed(2) : ""}
                      readOnly
                      tabIndex={-1}
                    />
                  ),
                },
              ]}
            />
          </div>

          <div className="mt-4 flex flex-wrap items-center justify-between gap-2">
            <h4 className="text-sm font-semibold text-slate-800">Lista de productos</h4>
            <button
              type="button"
              className="inline-flex items-center gap-2 rounded-md border border-teal-200 bg-teal-50 px-3 py-1.5 text-sm font-medium text-teal-900"
              onClick={openSaleItemsModal}
            >
              Ver / editar lista
              <kbd className="kbd-badge">Alt + V</kbd>
            </button>
          </div>
          <div className="mt-2 border rounded-md border-zinc-200 overflow-hidden">
            <table className="w-full text-sm">
              <thead className="bg-zinc-50 text-left text-xs uppercase text-zinc-500">
                <tr>
                  <th className="px-3 py-2">Producto</th>
                  <th className="px-3 py-2">Cant</th>
                  <th className="px-3 py-2">Unitario</th>
                  <th className="px-3 py-2">Subtotal</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-zinc-100">
                {displayedItems.map(({ item, originalIndex }) => (
                  <tr key={`${item.productId}-${originalIndex}`}>
                    <td className="px-3 py-2 font-medium text-zinc-900">{item.productName || item.productId}</td>
                    <td className="px-3 py-2 font-medium text-zinc-900">{item.quantity}</td>
                    <td className="px-3 py-2 font-medium text-zinc-900">{item.unitValue?.toFixed(2)}</td>
                    <td className="px-3 py-2 font-medium text-zinc-900">{item.total?.toFixed(2)}</td>
                  </tr>
                ))}
                {items.length === 0 && (
                  <tr>
                    <td colSpan={4} className="px-3 py-4 text-center text-zinc-500">
                      Agrega items a la venta.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>

          <button
            onClick={handleCreateSale}
            className="btn-primary mt-4"
            disabled={items.length === 0}
          >
            Registrar venta
            <kbd className="kbd-badge">Alt + Enter</kbd>
          </button>
          {error && <p className="mt-2 text-sm text-rose-600">{error}</p>}
          {lastSaleId && (
            <div className="mt-4 rounded-md border border-zinc-200 bg-zinc-50 p-3 text-sm text-zinc-800">
              <p className="font-medium text-zinc-900">Venta registrada: {lastSaleId}</p>
              {electronicDocument ? (
                <p>
                  Documento {electronicDocument.requestedDocumentType || REQUESTED_DOCUMENT_TYPE}: {electronicDocument.numeroDocumento} · Estado {electronicDocument.estado}
                  {" "}
                  <a className="text-zinc-900 underline" href={`/documentos/${electronicDocument.id}/tirilla`}>
                    Imprimir tirilla
                  </a>
                </p>
              ) : (
                <p>Generando documento electrónico...</p>
              )}
            </div>
          )}
        </div>

        {isProductModalOpen && (
          <div className="fixed inset-0 z-50 flex items-start justify-center bg-black/20 p-4 pt-[10vh] backdrop-blur-sm">
            <div className="w-full max-w-lg rounded-xl bg-white p-4 shadow-xl ring-1 ring-zinc-900/5">
              <div className="mb-3">
                <input
                  ref={searchInputRef}
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                  placeholder="Buscar producto..."
                  value={productSearch}
                  onChange={(e) => {
                    setProductSearch(e.target.value);
                    setSelectedProductIndex(-1);
                  }}
                  onKeyDown={(e) => {
                    if (e.key === "ArrowDown" || (e.key === "Tab" && !e.shiftKey)) {
                      e.preventDefault();
                      setSelectedProductIndex((prev) =>
                        prev < products.length - 1 ? prev + 1 : 0
                      );
                    } else if (e.key === "ArrowUp" || (e.key === "Tab" && e.shiftKey)) {
                      e.preventDefault();
                      setSelectedProductIndex((prev) =>
                        prev > 0 ? prev - 1 : products.length - 1
                      );
                    } else if (e.key === "Enter" && selectedProductIndex >= 0) {
                      e.preventDefault();
                      const product = products[selectedProductIndex];
                      if (product) {
                        handleSelectProduct(product);
                        setSelectedProductIndex(-1);
                      }
                    }
                  }}
                />
              </div>
              <div className="max-h-[300px] overflow-y-auto">
                {products.length === 0 ? (
                  <p className="p-2 text-center text-sm text-zinc-500">
                    No se encontraron productos.
                  </p>
                ) : (
                  <ul className="divide-y divide-zinc-100">
                    {products.map((product, index) => (
                      <li
                        key={product.id}
                        className={`cursor-pointer px-3 py-2 hover:bg-zinc-50 ${index === selectedProductIndex ? "bg-zinc-100" : ""}`}
                        onClick={() => {
                          handleSelectProduct(product);
                          setSelectedProductIndex(-1);
                        }}
                      >
                        <div className="font-medium text-zinc-900">
                          {product.name}
                        </div>
                        <div className="text-xs text-zinc-500">
                          Interno: {product.internalProductCode} · Barras: {product.barcode || "—"} | Stock: {product.stock}
                        </div>
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            </div>
          </div>
        )}

        {isCodeMatchModalOpen && (
          <div className="fixed inset-0 z-50 flex items-start justify-center bg-black/20 p-4 pt-[10vh] backdrop-blur-sm">
            <div
              ref={codeMatchModalRef}
              className="w-full max-w-2xl rounded-xl bg-white p-4 shadow-xl ring-1 ring-zinc-900/5"
              role="dialog"
              aria-modal="true"
              aria-labelledby="code-match-title"
              tabIndex={-1}
              onKeyDown={(e) => {
                if (e.key === "ArrowDown" || (e.key === "Tab" && !e.shiftKey)) {
                  e.preventDefault();
                  setSelectedCodeMatchIndex((prev) =>
                    prev < codeMatches.length - 1 ? prev + 1 : 0
                  );
                } else if (e.key === "ArrowUp" || (e.key === "Tab" && e.shiftKey)) {
                  e.preventDefault();
                  setSelectedCodeMatchIndex((prev) =>
                    prev > 0 ? prev - 1 : codeMatches.length - 1
                  );
                } else if (e.key === "Enter") {
                  e.preventDefault();
                  const product = codeMatches[selectedCodeMatchIndex];
                  if (product) {
                    handleSelectProduct(product);
                  }
                }
              }}
            >
              <h3 id="code-match-title" className="text-sm font-semibold text-zinc-900">
                Varios productos con el mismo código
              </h3>
              <p className="mt-1 text-sm text-zinc-600">
                Usa flechas para moverte, Enter para elegir y Esc para cerrar.
              </p>
              <ul className="mt-3 max-h-[360px] divide-y divide-zinc-100 overflow-y-auto">
                {codeMatches.map((product, index) => {
                  const price = calculateLine(product, 1, saleType, 0, ibuaLowRate, ibuaHighRate).unitPrice;
                  return (
                    <li
                      key={product.id}
                      className={`cursor-pointer px-3 py-2 ${index === selectedCodeMatchIndex ? "bg-zinc-100" : "hover:bg-zinc-50"}`}
                      onClick={() => handleSelectProduct(product)}
                    >
                      <div className="font-medium text-zinc-900">{product.name}</div>
                      <div className="text-xs text-zinc-600">
                        Código interno: {product.internalProductCode} · Código de barras: {product.barcode || "—"}
                      </div>
                      <div className="text-xs text-zinc-600">
                        Precio: ${price.toLocaleString("es-CO", { minimumFractionDigits: 2, maximumFractionDigits: 2 })} · Stock: {product.stock ?? 0}
                      </div>
                    </li>
                  );
                })}
              </ul>
            </div>
          </div>
        )}

        {isCustomerModalOpen && (
          <div className="fixed inset-0 z-50 flex items-start justify-center bg-black/20 p-4 pt-[10vh] backdrop-blur-sm">
            <div className="w-full max-w-lg rounded-xl bg-white p-4 shadow-xl ring-1 ring-zinc-900/5">
              <div className="mb-3">
                <input
                  ref={customerSearchInputRef}
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                  placeholder="Buscar cliente..."
                  value={customerSearch}
                  onChange={(e) => {
                    setCustomerSearch(e.target.value);
                    setSelectedCustomerIndex(-1);
                  }}
                  onKeyDown={(e) => {
                    if (e.key === "ArrowDown" || (e.key === "Tab" && !e.shiftKey)) {
                      e.preventDefault();
                      setSelectedCustomerIndex((prev) =>
                        prev < customers.length - 1 ? prev + 1 : 0
                      );
                    } else if (e.key === "ArrowUp" || (e.key === "Tab" && e.shiftKey)) {
                      e.preventDefault();
                      setSelectedCustomerIndex((prev) =>
                        prev > 0 ? prev - 1 : customers.length - 1
                      );
                    } else if (e.key === "Enter") {
                      e.preventDefault();
                      const index = selectedCustomerIndex >= 0 ? selectedCustomerIndex : 0;
                      const customer = customers[index];
                      if (customer) applyCustomer(customer);
                    }
                  }}
                />
              </div>
              <ul className="max-h-[300px] divide-y divide-zinc-100 overflow-y-auto">
                {customers.map((customer, index) => (
                  <li
                    key={customer.id}
                    className={`cursor-pointer px-3 py-2 hover:bg-zinc-50 ${index === selectedCustomerIndex ? "bg-zinc-100" : ""}`}
                    onClick={() => applyCustomer(customer)}
                  >
                    <div className="font-medium text-zinc-900">{customer.name}</div>
                    <div className="text-xs text-zinc-500">
                      {customer.identificationType} {customer.identificationNumber} · {(customer.priceTier ?? "Detal")}
                    </div>
                  </li>
                ))}
              </ul>
            </div>
          </div>
        )}

        {isCheckoutModalOpen && (
          <div className="fixed inset-0 z-[60] flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
            <div
              className="max-h-[90vh] w-full max-w-lg overflow-y-auto rounded-xl bg-white p-6 shadow-2xl ring-1 ring-zinc-900/5"
              role="dialog"
              aria-modal="true"
              aria-labelledby="checkout-title"
              onKeyDown={(e) => {
                if (e.key !== "Enter") {
                  return;
                }
                const target = e.target as HTMLElement;
                if (!shouldConfirmCheckoutOnEnter(target)) {
                  return;
                }
                e.preventDefault();
                void confirmSale();
              }}
            >
              <h3 id="checkout-title" className="mb-4 text-lg font-bold text-zinc-900">Registrar venta</h3>
              <div className="space-y-3 text-sm text-zinc-800">
                <p><span className="text-zinc-500">Cliente:</span> {customerName.trim() || "CONSUMIDOR FINAL"}</p>
                <p>
                  <span className="text-zinc-500">Tarifa:</span>{" "}
                  <span className={`sales-type-badge inline-flex ${saleType === "mayor" ? "sales-type-badge-mayor" : saleType === "especial" ? "sales-type-badge-especial" : ""}`}>
                    {saleTypeLabel(saleType)}
                  </span>
                </p>
                <p><span className="text-zinc-500">Ítems:</span> {items.length}</p>
                <p><span className="text-zinc-500">Subtotal:</span> ${itemsSubtotal.toLocaleString("es-CO", { minimumFractionDigits: 2 })}</p>
                <p><span className="text-zinc-500">Impuestos:</span> ${Math.max(0, taxesTotal).toLocaleString("es-CO", { minimumFractionDigits: 2 })}</p>
              </div>

              <div className="mt-4 rounded-md border border-zinc-200 p-3">
                <p className="text-sm font-semibold text-zinc-900">Bolsas para empacar la compra (generan INCB)</p>
                <p className="mt-1 text-xs text-zinc-600">
                  Las bolsas de este modal siempre se entregan para empacar. Aplican INCB según el Art. 512-15, salvo exención Art. 512-16.
                  Las bolsas agregadas al carrito siguen siendo mercancía, sin INCB.
                </p>
                <div className="mt-3 grid gap-3 md:grid-cols-2">
                  <div>
                    <label className="mb-1 block text-sm font-medium text-zinc-700">Bolsa plástica pequeña</label>
                    <input
                      ref={smallBagInputRef}
                      className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                      type="number"
                      min="0"
                      value={smallBagQty}
                      onChange={(e) => setSmallBagQty(e.target.value)}
                    />
                    <p className="mt-1 text-xs text-zinc-600">
                      Precio ${smallBagBreakdown.subtotal.toLocaleString("es-CO")} · IVA ${smallBagBreakdown.iva.toLocaleString("es-CO")} · INCB ${smallBagBreakdown.incb.toLocaleString("es-CO")}
                      {smallBag?.isIncbExempt ? " · Exenta Art. 512-16" : ""}
                    </p>
                  </div>
                  <div>
                    <label className="mb-1 block text-sm font-medium text-zinc-700">Bolsa plástica grande</label>
                    <input
                      className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                      type="number"
                      min="0"
                      value={largeBagQty}
                      onChange={(e) => setLargeBagQty(e.target.value)}
                    />
                    <p className="mt-1 text-xs text-zinc-600">
                      Precio ${largeBagBreakdown.subtotal.toLocaleString("es-CO")} · IVA ${largeBagBreakdown.iva.toLocaleString("es-CO")} · INCB ${largeBagBreakdown.incb.toLocaleString("es-CO")}
                      {largeBag?.isIncbExempt ? " · Exenta Art. 512-16" : ""}
                    </p>
                  </div>
                </div>
              </div>

              <div className="mt-4">
                <div className="mb-2">
                  <label className="text-sm font-medium text-zinc-700">Método de pago</label>
                </div>
                <div className="space-y-2">
                  {paymentLines.map((line, index) => (
                    <div key={line.id} className="grid grid-cols-[1fr_7rem_auto] gap-2">
                      <select
                        className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                        value={line.method}
                        onChange={(e) =>
                          setPaymentLines((prev) =>
                            prev.map((item) =>
                              item.id === line.id ? { ...item, method: e.target.value as PaymentMethod } : item
                            )
                          )
                        }
                      >
                        <option value="efectivo">Efectivo</option>
                        <option value="credito">Crédito</option>
                        <option value="datafono">Tarjeta débito / Datáfono</option>
                        <option value="tarjeta_credito">Tarjeta crédito</option>
                        <option value="transferencia">Transferencia</option>
                        <option value="nequi">Nequi</option>
                        <option value="daviplata">Daviplata</option>
                      </select>
                      <input
                        className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                        type="number"
                        min="0"
                        step="0.01"
                        value={line.amount}
                        onChange={(e) => {
                          const nextAmount = e.target.value;
                          const isLastRow = index === paymentLines.length - 1;
                          if (paymentLines.length >= 2 && isLastRow) {
                            setLastPaymentOverridden(true);
                            setPaymentLines((prev) =>
                              prev.map((item) => (item.id === line.id ? { ...item, amount: nextAmount } : item))
                            );
                            return;
                          }

                          setLastPaymentOverridden(false);
                          setPaymentLines((prev) => {
                            const updated = prev.map((item) =>
                              item.id === line.id ? { ...item, amount: nextAmount } : item
                            );
                            return fillLastPaymentRemainder(updated, grandTotal, false);
                          });
                        }}
                      />
                      {index > 0 ? (
                        <button
                          type="button"
                          className="btn-secondary"
                          aria-label="Quitar método de pago"
                          onClick={() => {
                            setLastPaymentOverridden(false);
                            setPaymentLines((prev) => {
                              const next = prev.filter((item) => item.id !== line.id);
                              return next.length >= 2 ? fillLastPaymentRemainder(next, grandTotal, false) : next;
                            });
                          }}
                        >
                          ×
                        </button>
                      ) : (
                        <span />
                      )}
                    </div>
                  ))}
                </div>
                <button
                  type="button"
                  className="btn-secondary mt-2"
                  aria-label="Agregar método de pago"
                  onClick={() => {
                    setLastPaymentOverridden(false);
                    setPaymentLines((prev) =>
                      fillLastPaymentRemainder([...prev, nextPaymentLine(grandTotal, prev)], grandTotal, false)
                    );
                  }}
                >
                  +
                </button>
              </div>

              <div className="mt-4 space-y-1 border-t border-zinc-100 pt-3 text-sm text-zinc-800">
                <div className="flex justify-between">
                  <span>Total venta</span>
                  <span className="font-bold text-zinc-900">
                    ${grandTotal.toLocaleString("es-CO", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                  </span>
                </div>
                <div className="flex justify-between">
                  <span>Total cubierto</span>
                  <span>${paidTotal.toLocaleString("es-CO", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}</span>
                </div>
                <div className="flex justify-between">
                  <span>{cashChange > 0 ? "Cambio" : "Faltante"}</span>
                  <span className={missingTotal > 0 ? "font-semibold text-rose-700" : "font-semibold text-emerald-700"}>
                    ${(cashChange > 0 ? cashChange : missingTotal).toLocaleString("es-CO", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                  </span>
                </div>
              </div>

              {paymentLines.some((line) => line.method === "credito") &&
                (!identificationNumber.trim() || identificationNumber.trim() === "222222222222") && (
                <p className="mt-2 text-sm font-medium text-rose-700">
                  La venta a crédito requiere un cliente identificado (CC o NIT).
                </p>
              )}
              {error && <p className="mt-2 text-sm text-rose-600">{error}</p>}

              <div className="mt-6 flex gap-3">
                <button
                  type="button"
                  onClick={() => setIsCheckoutModalOpen(false)}
                  className="btn-secondary w-full"
                >
                  Cancelar
                </button>
                <button
                  ref={checkoutConfirmRef}
                  type="button"
                  onClick={() => {
                    void confirmSale();
                  }}
                  disabled={!canConfirmPayments(grandTotal, paymentLines, identificationNumber)}
                  className="btn-primary w-full"
                >
                  Confirmar
                </button>
              </div>
            </div>
          </div>
        )}

        {saleConfirmation && (
          <div className="fixed inset-0 z-[70] flex items-center justify-center bg-black/50 p-4">
            <div
              ref={saleConfirmationRef}
              className="sale-confirmation-modal"
              role="dialog"
              aria-modal="true"
              aria-labelledby="sale-confirmation-title"
              tabIndex={-1}
            >
              <h3 id="sale-confirmation-title" className="text-xl font-bold text-slate-900">
                Venta registrada
              </h3>
              <p className="mt-1 text-sm text-slate-600">
                Entrega el cambio al cliente. Pulsa Enter o Esc para iniciar una nueva venta.
              </p>
              <div className="mt-6 grid gap-4">
                <div className="sale-confirmation-metric">
                  <span>Total de la venta</span>
                  <strong>
                    ${saleConfirmation.grandTotal.toLocaleString("es-CO", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                  </strong>
                </div>
                <div className="sale-confirmation-metric">
                  <span>Valor pagado</span>
                  <strong>
                    ${saleConfirmation.paidAmount.toLocaleString("es-CO", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                  </strong>
                </div>
                <div className="sale-confirmation-metric sale-confirmation-change">
                  <span>Cambio a devolver</span>
                  <strong>
                    ${saleConfirmation.changeAmount.toLocaleString("es-CO", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                  </strong>
                </div>
              </div>
              <div className="mt-6 flex flex-col gap-3 sm:flex-row">
                <button type="button" className="btn-primary w-full" onClick={startNextSale}>
                  Nueva venta
                  <kbd className="kbd-badge">Enter / Esc</kbd>
                </button>
                {saleConfirmation.documentId ? (
                  <a
                    className="btn-secondary w-full"
                    href={`/documentos/${saleConfirmation.documentId}/tirilla`}
                    target="_blank"
                    rel="noreferrer"
                  >
                    Tirilla 80 mm
                  </a>
                ) : (
                  <button type="button" className="btn-secondary w-full" disabled>
                    Generando tirilla...
                  </button>
                )}
              </div>
            </div>
          </div>
        )}

        {isSaleItemsModalOpen && (
          <div className="modal-backdrop" role="presentation">
            <div
              ref={saleItemsModalRef}
              className="sales-items-modal"
              role="dialog"
              aria-modal="true"
              aria-labelledby="sale-items-title"
              tabIndex={-1}
            >
              <div className="flex items-start justify-between gap-3">
                <div>
                  <h3 id="sale-items-title" className="text-lg font-semibold text-slate-900">
                    Productos de la venta
                  </h3>
                  <p className="mt-1 text-sm text-slate-600">
                    Del más reciente al más antiguo. Flechas para moverte, Enter para editar, Esc para cerrar.
                  </p>
                </div>
                <button type="button" className="btn-secondary" onClick={closeSaleItemsModal}>
                  Cerrar
                </button>
              </div>

              <div className="sales-items-modal-list">
                <div className="sales-items-row bg-zinc-50 text-xs font-semibold uppercase text-zinc-600">
                  <span>Producto</span>
                  <span>Cantidad</span>
                  <span>Unitario</span>
                  <span>Subtotal</span>
                </div>
                {displayedItems.length === 0 ? (
                  <p className="px-3 py-4 text-center text-sm text-zinc-600">
                    No hay productos en la venta.
                  </p>
                ) : (
                  displayedItems.map(({ item, originalIndex }, displayIndex) => {
                    const active = displayIndex === saleItemsList.selectedIndex;
                    const editing = active && saleItemsList.editing;
                    return (
                      <div
                        key={`${item.productId}-${originalIndex}`}
                        ref={(node) => {
                          saleItemRowRefs.current[displayIndex] = node;
                        }}
                        className={`sales-items-row ${active ? "sales-items-row-active" : ""}`}
                      >
                        <span className="truncate font-medium">{item.productName || item.productId}</span>
                        {editing ? (
                          <input
                            ref={saleItemQtyRef}
                            className="sales-items-qty-input"
                            inputMode="decimal"
                            value={saleItemsList.draftQuantity}
                            onChange={(e) =>
                              setSaleItemsList((prev) => ({ ...prev, draftQuantity: e.target.value }))
                            }
                            onKeyDown={(e) => {
                              if (e.key === "Enter") {
                                e.preventDefault();
                                const liveDraft = e.currentTarget.value;
                                saleItemsListRef.current = {
                                  ...saleItemsListRef.current,
                                  draftQuantity: liveDraft,
                                };
                                commitSaleItemEdit();
                                setTimeout(() => saleItemsModalRef.current?.focus(), 0);
                              } else if (e.key === "Delete") {
                                e.preventDefault();
                                removeCartItem(originalIndex);
                                setTimeout(() => saleItemsModalRef.current?.focus(), 0);
                              } else if (e.key === "Escape") {
                                e.preventDefault();
                                setSaleItemsList((prev) => cancelSaleItemEdit(prev));
                                setTimeout(() => saleItemsModalRef.current?.focus(), 0);
                              }
                            }}
                          />
                        ) : (
                          <span>{item.quantity}</span>
                        )}
                        <span>{item.unitValue.toFixed(2)}</span>
                        <span>{item.total.toFixed(2)}</span>
                      </div>
                    );
                  })
                )}
              </div>

              <div className="mt-3 flex items-center justify-between text-sm text-slate-800">
                <span>{items.length} producto{items.length === 1 ? "" : "s"}</span>
                <span className="text-base font-bold text-slate-900">
                  Total ${grandTotal.toLocaleString("es-CO", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                </span>
              </div>
            </div>
          </div>
        )}
      </div>
    </Protected>
  );
}
