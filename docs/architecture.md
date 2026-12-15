# Arquitectura del ERP

## 1. Decisiones de stack

| Capa | Tecnología | Justificación |
|---|---|---|
| Frontend | Angular 19 (standalone + signals) | Framework enterprise, convenciones fuertes, RxJS para tiempo real, excelente para apps grandes de larga vida |
| Backend | .NET 9 (C#) | Rendimiento top, LTS, EF Core, ecosistema maduro para dominios financieros/contables |
| BD | SQL Server **o** PostgreSQL por despliegue | EF Core abstrae el motor; `Database:Provider` por servicio |
| Mensajería | RabbitMQ + MassTransit | Eventos de integración, outbox pattern, sagas |
| Cache | Redis | Sesiones, catálogos, idempotencia |
| Gateway | YARP | Reverse proxy nativo .NET, routing por prefijo |
| Auth | Identity service + JWT (OpenIddict opcional) | SSO, refresh tokens, claims por empresa/rol |
| WhatsApp | Evolution API (Baileys) | Multi-número, gratis, QR pairing |

## 2. Microservicios por módulo

Cada módulo es un servicio autónomo con **su propia base de datos** (database-per-service):

```
Services/
├── Identity   → autenticación, usuarios, roles/permisos
├── Tenant     → empresas, sucursales, rubros, feature flags por empresa
├── Accounting → contabilidad general
├── Finance    → finanzas (CxC, CxP, presupuesto)
├── Logistics  → inventario/compras/almacén
├── HR         → recursos humanos
├── Treasury   → bancos/tesorería
├── CRM        → clientes, propiedades, WhatsApp
└── Systems    → auditoría, integraciones, parámetros
```

### Estructura interna de cada servicio (Clean Architecture en un proyecto)

```
Erp.Services.X/
├── Domain/          # Entidades, agregados, eventos de dominio, invariantes
├── Application/     # Casos de uso (commands/queries), DTOs, validaciones
├── Infrastructure/  # DbContext, repositorios, integraciones externas
├── Api/             # Controllers/endpoints, filtros, middleware
└── Program.cs
```

## 3. Comunicación entre servicios

- **Síncrona**: REST vía gateway solo para consultas puntuales (evitar chatty).
- **Asíncrona**: eventos de integración por RabbitMQ — cada servicio publica
  eventos de su agregado (p.ej. `InvoiceIssued`, `PaymentReceived`,
  `PurchaseOrderReceived`, `EmployeePayrollClosed`) y los demás se suscriben.
- **Transactional Outbox** en `Erp.Infrastructure`: los eventos se guardan en
  la misma transacción de BD y un dispatcher los publica — garantiza
  consistencia eventual sin transacciones distribuidas.

### Contratos de eventos críticos

| Evento | Productor | Consumidores |
|---|---|---|
| `InvoiceIssued` | Sales | Accounting, Finance, Logistics, CRM |
| `PaymentReceived` | Treasury | Finance (imputación a CxC), Accounting |
| `PurchaseOrderReceived` | Logistics | Accounting (compras/pasivo) |
| `CostOfGoodsSold` | Logistics | Accounting (salida valorizada) |
| `StockMovementRecorded` | Logistics | Accounting (ajustes de inventario) |
| `EmployeePayrollClosed` | HR | Accounting |
| `NotificationRequested` | Cualquier servicio | Systems (notificaciones in-app) |

## 4. Multi-tenancy (multiempresa)

Modelo **híbrido** soportado por `Erp.Infrastructure`:

- **Shared schema + `TenantId`** (default): un `DbContext` por servicio, todas las
  entidades heredan `ITenantEntity` y EF Core aplica `HasQueryFilter` global.
  Menor costo operativo, ideal para el SaaS principal.
- **Database-per-tenant** (opcional por empresa VIP): el `ITenantConnectionResolver`
  resuelve la cadena de conexión desde el catálogo de tenants (servicio Tenant).

Resolución del tenant (en orden): claim `tenant_id` del JWT → header `X-Tenant-Id`
→ subdominio. El middleware valida que el usuario tenga acceso a esa empresa.

## 5. Multi-rubro / configurabilidad por sector

El servicio **Tenant** mantiene `SectorTemplates`: cada rubro (inmobiliaria,
retail, servicios, manufactura, construcción) define:

- Plan de cuentas base (Accounting)
- Módulos activos y feature flags
- Catálogos propios (p.ej. tipos de propiedad en inmobiliaria)
- Campos personalizados (`custom_fields` JSON por entidad)
- Numeradores y formatos de documentos por país/empresa

Al crear una empresa se aplica la plantilla y luego se ajusta por empresa.

## 6. Seguridad

- JWT emitido por Identity con claims: `sub`, `tenant_id`[], `roles`, `permissions`.
- Autorización por políticas: `HasPermission("accounting.journal.post")`.
- Auditoría transversal: Systems consume `EntityChangedAudit` de todos los servicios.
- Rate limiting y CORS en el gateway. Secrets fuera del repo (user-secrets/env).

## 7. Observabilidad y resiliencia

- Serilog estructurado + OpenTelemetry (traces/metrics) exportable a OTLP.
- Stack local en `docker-compose.yml`: Grafana Alloy (colector OTLP) +
  Jaeger (UI de trazas en `:16686`). Cada servicio exporta vía `Otlp:Endpoint`.
- Health checks por servicio (`/health`, `/health/ready`) agregados en gateway.
- Polly: retries con backoff, circuit breaker, timeouts en HttpClient.

## 8. Despliegue

- `docker-compose.yml` local: SQL Server + Postgres + RabbitMQ + Redis +
  Evolution API + (opcional) cada servicio.
- Producción sugerida: Kubernetes o Azure Container Apps; BD gestionada
  (Azure SQL / RDS PostgreSQL); RabbitMQ gestionado (CloudAMQP/Azure Service Bus).
