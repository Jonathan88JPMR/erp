# Detalle funcional de módulos

## 1. Identity (`Erp.Services.Identity`)

- Login, MFA opcional, refresh tokens, recuperación de contraseña.
- Usuarios, roles, permisos granulares por módulo (`modulo.entidad.accion`).
- Asignación usuario↔empresas (un usuario puede operar N empresas).
- Agregados: `User`, `Role`, `Permission`, `UserTenantAccess`.

## 2. Tenant (`Erp.Services.Tenant`)

- Empresas (tenant), sucursales, moneda, zona horaria, plan fiscal.
- `SectorTemplate` por rubro: inmobiliaria, retail, servicios, manufactura, construcción.
- Feature flags y parámetros por empresa (`custom_fields`, numeradores, logos).
- Agregados: `Company`, `Branch`, `SectorTemplate`, `CompanySetting`.

## 3. Contabilidad (`Erp.Services.Accounting`)

- Plan de cuentas jerárquico multi-empresa, centros de costo.
- Asientos contables (doble partida), asientos automáticos desde eventos
  (`InvoiceIssued`, `PaymentReceived`, `StockMovementRecorded`).
- Libros mayor/diario, balance, estado de resultados, cierres de período.
- Agregados: `Account`, `JournalEntry`, `JournalLine`, `FiscalPeriod`, `CostCenter`.

## 4. Finanzas (`Erp.Services.Finance`)

- Cuentas por cobrar/pagar, vencimientos, aging.
- Presupuestos por centro de costo, control de ejecución.
- Flujo de caja proyectado, indicadores financieros.
- Agregados: `Receivable`, `Payable`, `Budget`, `CashFlowProjection`.

## 5. Logística (`Erp.Services.Logistics`)

- Productos/servicios, almacenes, stock por ubicación, kardex.
- Compras: requisición → orden → recepción → factura.
- Transferencias entre almacenes, ajustes de inventario, valorización
  (PEPS/UEPS/promedio configurable por empresa).
- Agregados: `Product`, `Warehouse`, `StockItem`, `PurchaseOrder`, `StockMovement`.

## 6. Recursos Humanos (`Erp.Services.HR`)

- Empleados, contratos, organigrama, cargos.
- Planillas: sueldos, bonos, descuentos, aportes, planillas por período.
- Asistencia, vacaciones, permisos, evaluaciones de desempeño.
- Publica `EmployeePayrollClosed` → contabiliza provisiones y pago.
- Agregados: `Employee`, `Contract`, `Payroll`, `PayrollLine`, `Attendance`.

## 7. Tesorería (`Erp.Services.Treasury`)

- Bancos y cuentas bancarias, cajas chicas.
- Pagos y cobranzas, cheques, transferencias, conciliación bancaria.
- Integración con Finance (aplica pagos a CxC/CxP) y Accounting (asientos).
- Agregados: `BankAccount`, `Payment`, `Collection`, `BankReconciliation`.

## 8. CRM Inmobiliario (`Erp.Services.CRM`)

- Clientes/leads, pipeline de ventas, actividades, cotizaciones.
- **Inmobiliaria**: propiedades (tipo, ubicación, precio, estado), proyectos,
  reservas, ventas, agentes/comisiones.
- **WhatsApp (Evolution API)**: enviar/recibir mensajes, plantillas, historial
  por cliente, asignación a agentes, notas automáticas en el timeline.
- Publica `InvoiceIssued`/`PropertyReserved` → Finance/Accounting.
- Agregados: `Customer`, `Lead`, `Property`, `Opportunity`, `WhatsAppConversation`, `WhatsAppMessage`.

## 9. Sistemas (`Erp.Services.Systems`)

- Auditoría centralizada (consume `AuditEvent` de todos los servicios).
- Parámetros globales, integraciones externas (SUNAT/OSE si aplica), jobs.
- Salud del sistema, logs, notificaciones (email/push/in-app).
- Agregados: `AuditLog`, `IntegrationEndpoint`, `ScheduledJob`, `Notification`.

## Matriz de interacción típica (venta inmobiliaria)

1. CRM: cliente reserva propiedad → `PropertyReserved`.
2. CRM emite venta/factura → `InvoiceIssued` → Accounting (asiento venta),
   Finance (CxC).
3. Treasury registra cobro → `PaymentReceived` → Finance aplica CxC,
   Accounting asiento banco, CRM actualiza estado.
4. HR cierra planilla → `EmployeePayrollClosed` → Accounting provisión,
   Treasury pago programado.
