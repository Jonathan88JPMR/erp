# Roadmap de implementación

## Fase 0 — Fundaciones (hecho en este scaffold)

- [x] Solución backend con microservicios por módulo
- [x] BuildingBlocks: SharedKernel (entidades base, eventos, Result) e
      Infrastructure (DbContext multi-tenant, multi-motor, outbox)
- [x] API Gateway (YARP)
- [x] docker-compose con SQL Server, PostgreSQL, RabbitMQ, Redis, Evolution API
- [x] Frontend Angular con shell y lazy-loading por módulo

## Fase 1 — Núcleo transversal

- [x] Identity: login JWT, usuarios, roles, permisos, usuario↔empresas
- [x] Tenant: CRUD empresas, rubros/plantillas, feature flags
- [x] Frontend: shell (login, selector de empresa, menú por permisos), interceptors (JWT + `X-Tenant-Id`)

## Fase 2 — Contabilidad base

- [x] Plan de cuentas, asientos manuales, balance/mayor
- [x] Outbox + eventos de integración (RabbitMQ/MassTransit)
- [ ] Cierres de período, centros de costo, asientos automáticos de compras/inventario

## Fase 3 — Operativa

- [x] CRM: clientes, leads, propiedades, pipeline (OpportunityWon → CxC)
- [x] WhatsApp: integración Evolution API (envío/recepción, timeline por cliente, lead automático)
- [x] Tesorería: bancos, movimientos, conciliación básica
- [x] Finanzas: CxC/CxP conectado a eventos (aging de saldos)
- [ ] Asignación de agentes, notificaciones, media en WhatsApp
- [ ] Aplicación de pagos a CxC específica por cliente/documento

## Fase 4 — Logística y RRHH

- [x] Productos, almacenes, stock, kardex, órdenes de compra (recepción → CxP)
- [x] Empleados, contratos, planilla (cierre → asiento provisión), asistencia
- [ ] Transferencias entre almacenes, valorización PEPS/UEPS
- [ ] Descuentos/aportes en planilla por país, vacaciones

## Fase 5 — Enterprise

- [x] Sistemas: auditoría central transversal (EntityChangedAudit en cada SaveChanges → Systems) + notificaciones
- [x] Reportes: balance de comprobación y libro mayor + exportación CSV
- [x] Multi-moneda: tipos de cambio y conversión en Finanzas
- [x] Despliegue: Dockerfile por servicio + docker-compose completo (9 servicios + gateway + infra)
- [x] Multi-idioma (i18n Angular: I18nService + pipe `t` + selector ES/EN en el sidebar) y jobs programados (RecurringJob base: depreciación mensual automática + liberación de reservas vencidas)
- [ ] Formatos fiscales por país adicionales (el motor de impuestos ya es configurable)
- [ ] Kubernetes/Azure Container Apps, CI/CD, OpenTelemetry → observabilidad

## Fase 6 — Núcleo comercial y configurabilidad (Onda A)

- [x] Numeradores correlativos por empresa/serie (`document_sequences` + `ISequenceGenerator` en cada servicio: COT-000001, F001-00000001, JE-000001)
- [x] Parámetros por empresa en `Company.Parameters` (JSON: taxRate, taxName, costingMethod, series, cuentas contables) + GET/PUT `/api/companies/{id}/parameters`
- [x] Ventas (`Erp.Services.Sales`, puerto 5110): cotización → pedido → factura/boleta, motor de impuestos configurable (`Sales:Taxes`: GRAVADA/EXONERADA/INAFECTA)
- [x] Evento `InvoiceIssued` → Finanzas crea CxC por el total; Contabilidad asienta venta (121 debe / 70 haber / 40 IGV)
- [x] Activos fijos en Contabilidad: registro, depreciación lineal mensual `POST /api/fixedassets/depreciate?period=` → asiento automático (68/39), idempotente por período
- [x] Frontend: módulo Ventas (cotizaciones/pedidos/comprobantes) + tab Activos Fijos en Contabilidad
- [x] Facturación electrónica SUNAT: `ElectronicDocument` + generador UBL 2.1 + `IEInvoiceProvider` (Simulated para dev / OSE por HTTP configurable) + auto-envío al emitir (`Sunat:AutoSend`) + endpoints `/api/einvoicing/{id}/send|status|xml` — verificado: F001-00000001 aceptada, rechazo 4017 factura sin RUC
- [x] Notas de crédito: `POST /api/invoices/{id}/credit-note` (referencia + motivo), UBL `CreditNote` con DiscrepancyResponse, al emitir revierte CxC en Finanzas + asiento en Contabilidad + devuelve stock en Logística
- [x] `ICompanyParameters` (Erp.Infrastructure): lee `Company.Parameters` del servicio Tenant vía HTTP con JWT reenviado + caché 5 min; aplicado en Sales vía `EffectiveTaxEngine` (taxRate/taxName por empresa sobreescriben Sales:Taxes)

## Onda B — Configurabilidad profunda

- [x] Campos personalizados: `TenantEntity.CustomFields` (JSON en todas las entidades) + `CustomFieldDefinition` por empresa/entidad en Tenant (`/api/customfields`)
- [x] Flujos de aprobación cross-service: `ApprovalRequested`/`ApprovalDecided`, reglas por entidad+monto en Sistemas (`/api/approvals`), auto-aprobación sin regla, notificación al pendiente; implementado en `PurchaseOrder.Send` (Draft→PendingApproval→Ordered/Rejected)
- [x] Centros de costo: `CostCenter` + `JournalLine.CostCenterId` + reporte `/api/reports/by-cost-center`
- [x] Permisos granulares en endpoints: `[RequirePermission("modulo.entidad.accion")]` con comodines (`*`, `modulo.*`) en 48 endpoints mutantes; roles seed Vendedor/Contador + usuario vendedor/vendedor123

## Onda C — Expansión por rubro

- [x] Inmobiliario: `RentalContract` + cronograma de cuotas mensuales automático, cobro de cuota → `PaymentReceived` (integra con Tesorería/Contabilidad), terminación libera la propiedad; `Reservation` con vencimiento y `release-expired`; estados de propiedad: Available/Reserved/Rented/Sold
- [x] Proyectos (Finanzas): presupuesto vs. ejecutado, `ProjectCost` por categoría, `GET /api/projects/summary` con % ejecutado
- [x] Manufactura (Logística): `BillOfMaterial` + `ProductionOrder` (`OP-000001`); completar consume componentes (Out) e ingresa producto terminado (In) con validación de stock
- [x] POS: `POST /api/pos/checkout` crea y emite comprobante en una llamada; `InvoiceIssued` ahora lleva líneas → Logística descuenta stock automáticamente
- [x] Frontend: tab Alquileres en CRM (contratos + cuotas + cobrar), tab Producción en Logística, página Finanzas real (CxC + aging + CxP + Proyectos)

## Production readiness

- [x] Migraciones EF: `Initial` en los 10 servicios; `decimal(18,2)` por convención global; `UseErpDatabaseAsync` aplica `Migrate()` en relacionales (dev o `Database:AutoMigrate=true` en docker-compose)
- [x] Jobs programados (`RecurringJob` en Erp.Infrastructure): `DepreciationJob` (día 1 de cada mes, período anterior, multi-tenant) y `RentalMaintenanceJob` (libera reservas vencidas cada N min, `Jobs:RentalMaintenanceMinutes`)
- [x] Multi-sucursal transversal: `BranchId` en JournalEntry/PurchaseOrder/SalesOrder/Invoice + filtro `?branchId=` en listados (maestro `Branch` en Tenant)
- [x] Secuencias por tenant en procesos sin contexto: `ISequenceGenerator.NextForTenantAsync`
- [x] OpenTelemetry: `AddErpObservability` en los 10 servicios (trazas ASP.NET + HttpClient + MassTransit, métricas de runtime; OTLP solo si `Otlp:Endpoint` configurado)
- [ ] Kubernetes/Azure Container Apps, certificado digital real (.pfx) para firma XML SUNAT
