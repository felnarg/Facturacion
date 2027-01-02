# Manual de usuario y operación de Zupply

Zupply es la aplicación web de operación de tienda: catálogo, compras, inventario, clientes, ventas de caja, crédito y facturación electrónica DIAN. Este documento es la fuente única del manual. La pantalla `/manual` de la aplicación lee este mismo archivo, de modo que cada cambio fusionado a la rama principal queda disponible dentro de Zupply.

Última revisión normativa: 2 de enero de 2027.

## 1. Introducción, arquitectura y acceso

### 1.1 Qué hace Zupply

Zupply cubre el ciclo diario de un punto de venta:

1. Crear productos con precio, márgenes e impuestos colombianos.
2. Registrar proveedores y compras.
3. Recibir mercancía e impactar inventario.
4. Vender en caja, de contado o a crédito.
5. Emitir el documento electrónico correspondiente (tiquete POS o factura de venta).
6. Imprimir la tirilla de 80 mm o 58 mm.
7. Administrar usuarios, roles y tickets de soporte.

### 1.2 Arquitectura general

La interfaz `zupplyfront` habla con un API Gateway. Detrás del gateway hay microservicios independientes: catálogo, inventario, compras, ventas, clientes, kardex, usuarios, facturación electrónica y notificaciones. Los servicios se comunican con eventos RabbitMQ. Cada empresa opera aislada por tenant: el token JWT incluye `tenant_id` y `sucursal_id`, y las consultas solo devuelven datos de esa empresa.

### 1.3 Acceso (`/login`)

1. Abre `/login`.
2. Escribe correo y contraseña.
3. Pulsa **Entrar**. También puedes enviar el formulario con Enter.

Si ya hay sesión, la pantalla muestra el usuario, el correo, los roles y un resumen de permisos. Desde ahí puedes ir al inicio.

El registro crea una cuenta; los roles y permisos los asigna un administrador. Nadie obtiene módulos extra solo por registrarse.

### 1.4 Roles y permisos

Los roles del sistema incluyen Super Administrador, Administrador de Tienda, Gestor de Inventario, Supervisor de Cajas, Cajero, Recopilador, Repartidor y Cliente. El menú solo muestra los módulos para los que el usuario tiene al menos un permiso.

| Módulo | Permisos típicos |
| --- | --- |
| Catálogo | `catalog.read`, `catalog.manage` |
| Inventario | lectura y ajuste de stock |
| Compras y proveedores | gestión de proveedores y stock |
| Ventas y documentos | crear pedidos y cobrar en POS |
| Clientes | lectura de pedidos propios o de todos |
| Kardex | `kardex.read`, `kardex.manage` |
| Usuarios | administración IAM |
| Tickets | revisión reservada a administradores |

### 1.5 Aislamiento multi-tenant

Cada sesión pertenece a una empresa y a una sucursal. El encabezado muestra el usuario y el identificador de empresa cuando hay sesión. Un usuario de la empresa A no ve productos, ventas, documentos ni tickets de la empresa B.

## 2. Navegación y atajos de teclado

Zupply se puede operar sin mouse.

### 2.1 Barra superior

La barra fija muestra:

- Botón de menú hamburguesa (`☰`) con la insignia **Alt**.
- Marca Zupply.
- Título de la sección actual.
- Insignia de usuario y empresa.
- Campana de notificaciones internas, visible para Super Administrador y Administrador de Tienda, con el número de avisos sin leer.
- Botón **?** de ayuda de atajos.
- **Salir** o **Entrar**.

La burbuja de tickets permanece abajo a la derecha, salvo al imprimir la tirilla.

### 2.2 Abrir el menú con Alt

1. Toca **Alt** y suéltala, sin pulsar otra tecla.
2. El menú hamburguesa se abre o se cierra.
3. El foco pasa a la opción de la ruta actual, o a la primera opción.

`Alt+Tab`, `Alt+Flecha izquierda`, `Alt+V`, `Alt+Enter` y otros atajos del sistema **no** abren el menú. Solo cuenta el toque aislado de Alt: se detecta al soltar la tecla si no hubo otra tecla durante la pulsación.

### 2.3 Moverse dentro del menú

| Tecla | Efecto |
| --- | --- |
| Flecha abajo | Siguiente opción; al final vuelve a la primera |
| Flecha arriba | Opción anterior; al inicio salta a la última |
| Inicio | Primera opción |
| Fin | Última opción |
| Enter o Espacio | Entra a la opción resaltada y cierra el menú |
| Esc | Cierra el menú y devuelve el foco |

La opción resaltada tiene un borde de alto contraste.

### 2.4 Otros atajos

| Tecla | Efecto |
| --- | --- |
| `?` | Abre el modal **Atajos de teclado**, si no estás escribiendo en un campo |
| `/` | Enfoca el buscador principal de la pantalla, si existe |
| `Alt + V` | En `/ventas`, abre la lista de productos de la venta actual |
| `Alt + Enter` | En `/ventas`, abre **Registrar venta** si el carrito tiene productos. No abre el menú hamburguesa |
| Tab / Mayús+Tab | Recorre campos y botones |
| Enter | Envía formularios y confirma búsquedas |
| Esc | Cierra menú, modal, ayuda o panel de ticket |

### 2.5 Mapa de pantallas

- `/` Dashboard
- `/login` Acceso
- `/catalogo` Productos
- `/proveedores` Proveedores
- `/compras` Compras y recepciones
- `/inventario` Existencias
- `/clientes` Clientes
- `/kardex` Cupos y crédito
- `/ventas` Caja
- `/documentos` Documentos electrónicos
- `/documentos/[id]/tirilla` Tirilla térmica
- `/tickets` Bandeja de soporte
- `/notificaciones` Notificaciones internas de administración
- `/usuarios` Usuarios, roles y permisos
- `/manual` Este manual

## 3. Catálogo de productos

Ruta: `/catalogo`.

### 3.1 Crear o editar un producto

Completa nombre, descripción, códigos, precio de costo o base, márgenes e impuestos. Guarda con el botón del formulario o con Enter si el foco está en un campo que envía el formulario.

Campos habituales:

- Nombre y descripción
- Código interno (puede repetirse entre productos distintos) y código de barras (único cuando está diligenciado)
- Código de proveedor
- Precio
- Porcentaje de venta detal, mayor y especial
- IVA
- INC (impuesto al consumo)
- IBUA (bebidas ultraprocesadas azucaradas): volumen en ml y gramos de azúcar por 100 ml
- ICUI (comestibles ultraprocesados; 0 % por defecto en reventa)

### 3.2 Márgenes

El precio de venta se calcula aplicando el margen correspondiente:

- Detal: margen de venta general
- Mayor: margen mayorista, si es mayor que cero; si no, usa el de detal
- Especial: margen especial, si es mayor que cero; si no, usa el de detal

### 3.3 Impuestos colombianos

Zupply trabaja con las tarifas de uso corriente en retail:

| Impuesto | Tarifas o uso |
| --- | --- |
| IVA | 0 %, 5 % o 19 %, según el producto |
| INC | Porcentaje de impuesto al consumo, cuando aplica |
| IBUA | Tarifa 2027 por cada 100 ml: menos de 5 g de azúcar añadido = $0; de 5 g a menos de 9 g = $42; 9 g o más = $73 |
| ICUI | 0 % por defecto en retail. El 20 % aplica a productores e importadores, no a la reventa |
| INCB | Impuesto a bolsas plásticas; tarifa por bolsa configurable (valor de referencia 73 COP). La caja lee `incbRate` desde `/api/sales/tax-config` |
| UVT 2027 | $55.673 (Resolución DIAN 000045 del 23 de diciembre de 2026), configurable en `TaxOptions` |

En caja, el total de cada línea suma subtotal + IVA + INC + IBUA + ICUI. El IBUA ya no se calcula como porcentaje del precio: usa volumen y azúcar del producto.

Las bolsas plásticas pequeña (`BOLSA-PEQ`) y grande (`BOLSA-GRA`) son productos de catálogo. Si el cajero las agrega al carrito como mercancía, se cobra precio + IVA y **no** hay INCB. Si se entregan en el modal **Registrar venta** para empacar la compra, aplica INCB según el Art. 512-15 ET, salvo exención del Art. 512-16.

Un producto con IVA 0 % debe conservar esa tarifa; no se reemplaza por 19 % al vender.

### 3.4 Buscar productos

Pulsa `/` o Enter en el campo de nombre para abrir la búsqueda. En el modal, usa flechas para resaltar y Enter para elegir. El buscador encuentra por nombre, código interno, código de barras, código de proveedor o descripción.

El listado de `/catalogo` muestra cada producto con **Editar** e **Historial**. **Historial** abre un modal inmutable con cada alta, cambio o baja: campo, valor anterior, valor nuevo, usuario y fecha en hora de Colombia (`America/Bogota`). En un cambio, el historial registra solo los campos que realmente cambiaron, incluida la descripción (`Description`). El endpoint es `GET /api/catalog/products/{id}/history`.

## 4. Proveedores y compras

### 4.1 Proveedores (`/proveedores`)

Registra **NIT o CC** (obligatorio), nombre, contacto, teléfono, correo y dirección. Si falta el NIT o CC, Zupply no guarda el proveedor y muestra el aviso correspondiente. El buscador filtra por nombre, NIT o CC, correo, contacto o teléfono. El listado muestra el NIT o CC y permite **Ver compras**, editar o eliminar.

**Ver compras** abre el historial de ese proveedor, de la más reciente a la más antigua, con fecha en hora de Colombia, factura, producto, cantidad y estado.

### 4.2 Compras (`/compras`)

1. Elige o busca el proveedor.
2. Indica el número de factura del proveedor.
3. Agrega productos, cantidades y costos. El costo unitario queda guardado en la compra.
4. En **Código interno**, Enter carga el producto. Si exactamente un producto tiene ese código, se selecciona de inmediato. Si dos o más productos comparten el mismo código interno, se abre un selector: flechas para moverte, Enter para elegir y Esc para cerrar.
5. Guarda la compra. Queda en estado **pendiente**.
6. Cuando llega la mercancía, confirma la recepción. El Kardex registra la entrada con el costo unitario de esa compra.

### 4.3 Pendiente frente a recibido

- **Pendiente**: la compra está registrada y todavía no mueve existencias como ingreso definitivo.
- **Recibido**: la recepción confirma la entrada. El inventario aumenta según las cantidades recibidas.

No uses un ajuste manual de inventario para reemplazar una recepción: la compra recibida es el rastro de origen.

## 5. Inventario

Ruta: `/inventario`.

Consulta existencias por producto. El stock debe coincidir con:

- Entradas por compras recibidas
- Salidas por ventas
- Ajustes explícitos de aumento o disminución

Si un producto queda en cero o en un nivel bajo, reponer con una compra o un ajuste justificado. Un desfase entre compras, ventas e inventario es un incidente operativo: repórtalo con la burbuja de tickets.

Las ventas **sí se permiten** cuando el stock es cero o insuficiente. En supermercado es habitual escanear un código equivocado y descuadrar existencias. Inventario descuenta la cantidad vendida aunque el saldo quede negativo, deja el movimiento `SaleOut` en el Kardex y, si el saldo final es menor que cero, genera una notificación interna de advertencia para el administrador de esa empresa.

Los ajustes piden producto y **Stock físico**. Junto al campo se muestra el **Stock en sistema**. Al ingresar el conteo (`0` o más), Zupply calcula al instante si hay aumento, disminución o si no hay cambio:

- Si el stock físico es mayor, aparece `+Δ (Aumento)`.
- Si es menor, aparece `-Δ (Disminución)`.
- Si es igual, aparece **Sin cambio** y el botón de aplicar queda deshabilitado.

Al confirmar, el sistema aplica el delta exacto para que la existencia coincida con el conteo y deja un movimiento `Adjustment` en el Kardex. Ya no hay selector manual de aumentar o disminuir.

### 5.1 Movimientos de inventario (Kardex)

La misma pantalla muestra **Movimientos de inventario (Kardex)**. Cada compra recibida, venta o ajuste deja una fila inmutable en `StockMovements` con tipo (`PurchaseIn`, `SaleOut`, `Adjustment`), delta, costo unitario, saldo posterior y fecha en hora de Colombia. El saldo posterior puede ser negativo después de una venta. Esos movimientos no se editan ni se borran. Puedes filtrar por producto y rango de fechas. El endpoint de consulta es `GET /api/inventory/movements`. Siempre se cumple `stock_inicial + comprado - vendido = stock_final`, incluso con saldos negativos.

## 6. Clientes y kardex / cuentas de crédito

### 6.1 Clientes (`/clientes`)

Registra nombre, correo, ciudad, teléfono, dirección, tipo y número de identificación (CC o NIT). El buscador encuentra por esos datos, incluido el número con o sin dígito de verificación.

Al crear o editar un cliente hay un selector visible **Tipo de cliente / Tarifa** con **Detal** (valor por defecto), **Mayor** y **Especial**. Esa tarifa se guarda en la ficha, aparece como distintivo en el listado de `/clientes` y caja la toma sola al buscar el cliente por CC o NIT.

La tarifa del cliente es **Detal** por defecto. Solo se marca **Mayor** o **Especial** cuando el cliente tiene esa condición explícita. El NIT se guarda sin dígito de verificación.

El listado de clientes incluye **Ver ventas** y **Editar**. **Ver ventas** abre el historial de ese cliente, de la más reciente a la más antigua, con fecha en hora de Colombia, documento, total y medios de pago. Cada venta tiene **Ver tirilla**. Esa acción consulta `GET /api/documentoselectronicos/by-sale/{saleId}`. Si el documento electrónico todavía se está generando, el endpoint responde 202 (`Generating`). Zupply reintenta unos segundos; si sigue sin estar listo, muestra "El documento electrónico todavía se está generando. Intenta de nuevo en unos segundos."

El cliente **consumidor final** no necesita ficha previa: en caja, si no hay identificación, Zupply usa `222222222222` y el nombre `CONSUMIDOR FINAL`.

### 6.2 Kardex (`/kardex`)

El kardex administra cuentas de crédito:

- Cupo aprobado
- Días de plazo
- Ventas a crédito
- Abonos
- Saldo y trazabilidad

Una venta a crédito exige cliente identificado (CC o NIT). No se puede fiar a consumidor final anónimo.

Antes de fiar, verifica cupo disponible y plazo. Un abono debe quedar asociado al cliente y, si aplica, a la venta.

## 7. Ventas y POS

Ruta: `/ventas`.

### 7.1 Flujo rápido de caja

1. `/ventas` emite siempre **Factura Electrónica de Venta (FEV)**. No hay selector de tipo de documento.
2. Si no escribes identificación, la venta se asocia a consumidor final `CC 222222222222`, nombre `CONSUMIDOR FINAL` y correo `consumidorfinal@example.com`.
3. En **Identificación**, Enter busca coincidencia exacta por cédula o NIT. Puedes escribir el NIT con o sin dígito de verificación (`901632266` o `901632266-2`) y con puntos o espacios. Si el cliente existe, se carga su ficha y su tarifa (`Detal` salvo Mayor o Especial) y el foco pasa al campo **Producto**. Si no existe, aparece un aviso y el carrito se conserva.
4. En **Cliente**, Enter abre el buscador. Usa flechas, Enter y Esc. No hay botón **Buscar cliente**. Al elegir un cliente, el foco también pasa a **Producto**. El tipo de documento del cliente se toma de su ficha; consumidor final usa CC.
5. **Tipo de venta** es un indicador de solo lectura, no un botón ni un selector. Lo dicta la ficha del cliente (`Mayor` o `Especial`) y, si no hay coincidencia o el cliente es consumidor final, queda en `Detal`.
6. En **Producto**, escribe el código de barras o el código interno y pulsa Enter para cargarlo sin buscar por nombre. Si hay exactamente una coincidencia, **no** se abre ningún modal: el producto queda seleccionado y el foco pasa a **Cantidad**. El modal de coincidencias solo aparece cuando **dos o más** productos comparten el mismo código interno; muestra nombre, códigos, precio de la tarifa activa y stock, y se recorre con flechas, Enter y Esc. Si el texto no es un código exacto, Enter abre la búsqueda por nombre. La cantidad queda en `1` y el campo se enfoca; si escribes cualquier dígito, incluido `1`, reemplaza ese `1` por defecto. Así, `1` y luego `2` forma `12` al primer intento. Enter o Tab agrega la línea con la cantidad escrita en ese momento. Zupply toma ese valor vigente y recalcula precio unitario, total y, al cobrar, los pagos. La lista muestra primero el producto más reciente. Encima de la lista aparece **Ver / editar lista [Alt + V]**. Las bolsas también pueden venderse aquí como mercancía, sin INCB.
7. `Alt + V` o el botón **Ver / editar lista** abre el listado de la venta. Flechas, Inicio y Fin recorren las filas; Enter edita la cantidad; `0` o Supr quita el ítem; Esc cancela la edición y un segundo Esc cierra el modal.
8. La tarifa de la venta es **Detal** por defecto. Si cargas un cliente Mayor o Especial, el módulo completo cambia de color y muestra un banner de supervisión.
9. Pulsa **Registrar venta [Alt + Enter]** o `Alt + Enter` desde cualquier campo de `/ventas`. `Alt + Enter` no abre el menú hamburguesa: el menú solo responde a un toque aislado de Alt. Se abre un solo modal de cobro con cliente, tarifa, ítems, subtotal, impuestos, bolsas, total, métodos de pago, valor cubierto y faltante o cambio. Al abrirse, el foco queda en **Bolsa plástica pequeña** con la cantidad seleccionada.
10. Las bolsas de ese modal siempre se entregan para empacar y generan INCB, salvo exención. Las bolsas del carrito siguen como mercancía. Tab recorre **Bolsa plástica pequeña**, **Bolsa plástica grande**, método y valor de pago, **+** y **Confirmar**.
11. Con **+** puedes partir el pago en varios métodos. Cada fila extra nace con el faltante y se puede quitar con **×**. Si hay dos o más métodos, el último se autocompleta con el valor restante de la venta cuando cambian las filas anteriores, se agrega o quita un método, o las bolsas modifican el total. El cajero puede escribir un valor mayor en la última fila para calcular cambio; ese override se reinicia si cambian las filas anteriores o el total. Si hay cualquier línea a crédito, el cliente debe estar identificado. Kardex solo carga la porción a crédito.
12. Confirma con Enter (salvo que el foco esté en **+**, **×** o **Cancelar**) o con **Confirmar**. Zupply registra la venta, genera la FEV y muestra un popup grande con **Total de la venta**, **Valor pagado** y **Cambio a devolver**. Enter o Esc inicia una nueva venta. Tras confirmar, Zupply consulta `GET /api/documentoselectronicos/by-sale/{saleId}`. Si el documento todavía se está generando, el endpoint responde 202 (`Generating`) y la caja reintenta unos segundos. Mientras tanto el botón muestra **Generando tirilla...**. Cuando el documento está listo, desde el popup puedes abrir la **Tirilla 80 mm**.

### 7.2 Contado, crédito y pago mixto

- Contado: el cajero indica el valor recibido; si hay efectivo de más, el modal muestra el cambio.
- Crédito: exige identificación del cliente.
- Mixto: por ejemplo efectivo + crédito o tarjeta + efectivo. El total cubierto debe alcanzar el total de la venta.

### 7.3 Tarifa Detal, Mayor y Especial

| Tarifa | Color de `/ventas` | Banner |
| --- | --- | --- |
| Detal | Colores normales de caja | Ninguno |
| Mayor | Superficie ámbar y borde naranja | `MODO VENTA AL POR MAYOR — VISIBLE PARA SUPERVISIÓN` |
| Especial | Superficie rosa y borde carmesí | `MODO VENTA ESPECIAL — VISIBLE PARA SUPERVISIÓN` |

Un cliente sin marca Mayor o Especial se atiende como Detal. El cajero no cambia la tarifa a mano: **Tipo de venta** es un distintivo estático derivado de la ficha.

### 7.4 Bolsas plásticas: mercancía frente a empaque

| Uso | IVA | INCB |
| --- | --- | --- |
| Bolsa vendida en el carrito, no usada para empacar | Precio + IVA configurado | `$0` |
| Bolsa de empaque con precio `$0` | `$0` | `$73` × cantidad, si aplica Art. 512-15 |
| Bolsa de empaque con precio mayor a `$0` | Precio + IVA | `$73` × cantidad, discriminado aparte |
| Bolsa exenta Art. 512-16 (reutilizable ANLA o biodegradable certificada) | Según precio | `$0` |

El INCB de empaque solo aplica si hay al menos un producto distinto de bolsa en la venta y el emisor es responsable de IVA. En `/catalogo` se marca **Exenta de INCB**. Inventario descuenta stock y deja `SaleOut` en ambos usos. En **Registrar venta** ya no hay casilla para cambiar el uso: las bolsas de ese modal son siempre de empaque.

### 7.5 FEV en caja y POS en el backend

`/ventas` siempre envía FEV. El backend conserva soporte POS para otros consumidores o tenants que lo necesiten. FEV y POS de contado admiten consumidor final `222222222222`. El cliente identificado es obligatorio cuando cualquier línea de pago es crédito. La tirilla de 80 mm lista cada medio y su valor.

Si el cliente pide factura a su nombre para costos, gastos o IVA descontable, hay que capturar su identificación real. Una FEV a consumidor final no sirve como soporte de costos, gastos ni impuestos descontables.

## 8. Facturación electrónica DIAN

### 8.1 Normas de referencia

La operación se alinea con:

- Resolución DIAN 000227 de 23 de septiembre de 2025 (resolución única tributaria), que compiló el régimen de factura electrónica y documentos equivalentes.
- Resolución DIAN 000045 del 23 de diciembre de 2026, que fija la UVT 2027 en $55.673.
- Estatuto Tributario, artículos 62, 65, 617 y 774, y NIIF para PYMES sección 13, sobre inventarios y soportes.
- Estatuto Tributario, artículos 420, 512-15 y 512-16; Oficio DIAN 015172; Conceptos DIAN 1940 de 2024 y 536 de 2026, sobre IVA e INCB de bolsas plásticas.
- Ley 2277 de 2022, artículo 513-4 del Estatuto Tributario (IBUA) y artículo 512-15 (INCB).
- Anexo técnico de factura electrónica UBL 2.1 y anexo del documento equivalente POS.
- Tarifas de IVA 0 %, 5 % y 19 %, INC, IBUA 2027 por 100 ml, ICUI e INCB vigentes.

La identificación `222222222222` con nombre consumidor final está prevista cuando el adquirente no entrega NIT ni identificación.

### 8.2 Documentos (`/documentos`)

La bandeja lista número, tipo, estado, fecha en hora de Colombia, CUFE/CUDE y acciones. Tipos habituales: FEV, nota crédito, nota débito, POS y ajuste POS.

Estados habituales: pendiente, generado, firmado, transmitido, aceptado, rechazado, contingencia, borrador.

Desde un documento puedes emitir, retransmitir, pasar a contingencia o abrir la tirilla, según el estado.

### 8.3 Emisor, numeración y ambiente

Cada tenant tiene emisor, NIT, resolución, prefijo y rango de numeración. El ambiente de pruebas DIAN se configura en el servicio de facturación. No reutilices un número fuera del rango autorizado.

### 8.4 Contingencia

Si la DIAN no responde, el documento puede quedar en contingencia. Hay fecha límite para transmitir. Revisa la bandeja y retransmite antes del vencimiento.

### 8.5 Tirilla 80 mm

La ruta `/documentos/[id]/tirilla` muestra la representación gráfica para impresora térmica. Puedes elegir 58 mm u 80 mm e imprimir. La tirilla incluye emisor, NIT, tipo, número, fecha en hora de Colombia (`America/Bogota`), cliente, resolución, líneas, impuestos, total, CUFE/CUDE y código QR.

En cada línea, los impuestos muestran la tarifa así: IBUA como `$<valor> / 100 ml`, INCB como `$<valor> / bolsa` y los demás impuestos como porcentaje (`19 %`).

Al imprimir se ocultan menú, barra y burbuja de tickets.

## 9. Usuarios, roles y sucursales

Ruta: `/usuarios`. Requiere permiso de lectura de usuarios.

Desde esta pantalla puedes:

- Crear usuarios con nombre, correo y contraseña
- Activar o desactivar cuentas
- Asignar roles
- Consultar y administrar permisos
- Trabajar con la sucursal asociada a la sesión

Un cajero no debe tener permisos de administración IAM. Un administrador de tienda sí puede crear cajeros de su empresa. El aislamiento por tenant impide administrar usuarios de otra empresa.

## 10. Burbuja de tickets y soporte

### 10.1 Reportar desde cualquier pantalla

La burbuja inferior derecha abre **Reportar un problema**. Debes haber iniciado sesión. Describe el error (mínimo 5 caracteres, máximo 2000). El ticket guarda la ruta de la pantalla. Esc cierra el panel.

### 10.2 Revisar tickets (`/tickets`)

Solo un administrador ve la bandeja. Puede filtrar por estado (abierto, en revisión, resuelto, descartado), dejar notas de resolución y guardar. Las fechas se muestran en hora de Colombia.

## 11. Buenas prácticas contables y operación diaria

### 11.1 Apertura

1. Inicia sesión con tu usuario, no con el de otra persona.
2. Confirma empresa y sucursal en el encabezado.
3. Revisa inventario de productos de alta rotación.
4. Confirma que `/documentos` no tenga rechazos ni contingencias vencidas.

### 11.2 Durante el día

- Identifica al cliente cuando pida factura a su nombre.
- En contado, si el comprador no se identifica, deja los campos vacíos: Zupply emite FEV a consumidor final `222222222222`.
- No fíes sin cupo ni identificación.
- Recibe compras el mismo día en que entra la mercancía.
- No ajustes inventario para “cuadrar” una venta mal registrada: corrige con el flujo correspondiente y deja rastro.
- Si una venta deja stock negativo, revisa la campana de notificaciones: suele indicar un código equivocado o un descuadre de inventario.

### 11.3 Cierre

1. Revisa ventas del día y documentos rechazados.
2. Confirma abonos de crédito.
3. Imprime o archiva tirillas cuando el cliente las pida.
4. Cierra sesión.

### 11.4 Conservación y soportes

Conserva XML, representación gráfica, notas crédito/débito y soportes de compra según los plazos tributarios aplicables. Un documento rechazado por la DIAN no es soporte válido hasta corregirlo y obtener aceptación.

### 11.5 Revisión periódica de normas

Las tarifas, anexos técnicos y resoluciones DIAN pueden cambiar. El repositorio incluye una revisión programada que consulta las fuentes oficiales y avisa si el texto de referencia cambió. Cuando eso ocurra, actualiza este manual y el comportamiento fiscal antes de seguir facturando.

## 12. Notificaciones internas

El microservicio de notificaciones guarda avisos internos por empresa. Cuando una venta deja el stock de un producto en negativo, Inventario publica el evento y Notificaciones crea una advertencia para los administradores de ese tenant (`superadmin` y `store_manager`).

La campana de la barra superior muestra el número de avisos sin leer. Al abrirla puedes leer el producto, los códigos, la venta, el stock previo, la cantidad vendida, el saldo negativo y la hora de Colombia. Puedes marcar una notificación o todas como leídas. La bandeja completa está en `/notificaciones`.

Un cajero u otro rol no administrador no ve estas advertencias. Una empresa no ve las notificaciones de otra.

Los endpoints, protegidos con JWT, son:

- `GET /api/notificaciones/internas`
- `GET /api/notificaciones/internas/unread-count`
- `PUT /api/notificaciones/internas/{id}/read`
- `PUT /api/notificaciones/internas/read-all`

## 13. Manual dentro de la aplicación

La opción **Manual** del menú abre `/manual`. Ahí puedes:

- Leer este documento
- Saltar por la tabla de contenido
- Buscar un tema con `/` o con el campo de búsqueda

Como `/manual` lee `docs/MANUAL.md`, cualquier PR que actualice el archivo y se fusione a `main` actualiza también la ayuda en la aplicación, sin copiar el texto a otro sitio.
