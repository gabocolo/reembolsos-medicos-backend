# Guía de Estimación de Proyectos de Software
**Fábrica de Software con Apoyo de IA**
Versión 1.0 | Documento de referencia para el agente de estimación

---

## 1. Propósito y Alcance

Este documento define el proceso estándar para estimar proyectos de desarrollo de software en nuestra organización. Está diseñado para ser usado como contexto base por el agente de estimación, asegurando que las estimaciones sean consistentes, trazables y ajustadas a nuestra capacidad real de entrega con apoyo de inteligencia artificial.

**Principio fundamental:** Estimamos esfuerzo, no tiempo. El tiempo se deriva del esfuerzo dividido entre la capacidad del equipo.

---

## 2. Unidades de Medida

### 2.1 Horas Hombre (HH)
Unidad base de estimación. Todo se convierte a horas hombre al final.

- **1 día de trabajo = 8 HH**
- **1 sprint (2 semanas) = 80 HH por desarrollador** (descontando ceremonias: ~72 HH netas)
- **Factor de disponibilidad estándar = 0.85** (descontando reuniones, soporte, imprevistos)

### 2.2 Story Points (SP) — Estimación Relativa
Usados en planning para estimación relativa con el equipo.

| Story Points | Complejidad | HH Aproximadas (con IA) | HH Aproximadas (sin IA) |
|---|---|---|---|
| 1 | Trivial (bug fix, ajuste de texto) | 1–2 HH | 2–4 HH |
| 2 | Simple (CRUD básico, formulario) | 3–5 HH | 6–10 HH |
| 3 | Mediana (integración sencilla, lógica de negocio) | 6–10 HH | 12–20 HH |
| 5 | Compleja (módulo con reglas, flujo multi-paso) | 12–20 HH | 24–40 HH |
| 8 | Muy compleja (motor, integración crítica) | 24–40 HH | 48–80 HH |
| 13 | Épica (debe descomponerse antes de estimar) | — | — |

> **Regla de oro:** Si una historia supera 8 SP, se descompone obligatoriamente antes de iniciar desarrollo.

### 2.3 Factor de Aceleración por IA (FAI)
Nuestra fábrica usa IA como copiloto de desarrollo. Esto reduce el esfuerzo en ciertas categorías:

| Tipo de tarea | FAI (reducción de esfuerzo) |
|---|---|
| Generación de código boilerplate | 60–70% menos |
| Escritura de tests unitarios | 50–60% menos |
| Documentación técnica | 50–65% menos |
| Consultas / debugging | 30–40% menos |
| Diseño de arquitectura | 10–20% menos |
| Lógica de negocio crítica | 10–15% menos |
| Estimación y análisis | 20–30% menos |

> **Importante:** El FAI aplica sobre el tiempo de ejecución, no elimina la necesidad de revisión humana. Siempre incluir tiempo de revisión y validación.

---

## 3. Fases de un Proyecto y sus Pesos Típicos

Cuando se estima un proyecto completo, el esfuerzo se distribuye aproximadamente así:

| Fase | % del esfuerzo total | Descripción |
|---|---|---|
| Análisis y levantamiento | 10–15% | Reuniones, documentación de requerimientos, user stories |
| Diseño (UX/UI + arquitectura) | 10–20% | Wireframes, diseño de base de datos, definición de APIs |
| Desarrollo frontend | 20–30% | Componentes, vistas, integración con APIs |
| Desarrollo backend | 25–35% | Lógica de negocio, APIs REST/GraphQL, integraciones |
| Base de datos | 5–10% | Modelado, migraciones, optimización de queries |
| QA y pruebas | 10–15% | Pruebas funcionales, regresión, pruebas de carga |
| Despliegue y DevOps | 5–10% | CI/CD, configuración de ambientes, monitoreo |
| Gestión de proyecto | 8–12% | Seguimiento, comunicación, documentación de entrega |

> Estos porcentajes son de referencia. Se ajustan según el tipo de proyecto (ver sección 5).

---

## 4. Proceso de Estimación Paso a Paso

### Paso 1: Clasificar el tipo de solicitud

Antes de estimar, identificar si es:
- **Proyecto nuevo** → estimación completa por fases
- **Evolutivo / mejora** → estimación por módulos o historias
- **Corrección de bugs** → estimación directa en HH
- **Spike técnico** → estimación fija (máx. 8–16 HH de investigación)

### Paso 2: Levantamiento de requerimientos mínimos

El agente debe identificar y documentar:

1. **Funcionalidades core** (qué debe hacer el sistema)
2. **Integraciones externas** (APIs de terceros, sistemas legacy)
3. **Roles de usuario** (cuántos tipos de usuario y sus permisos)
4. **Volumen de datos esperado** (afecta diseño de BD y performance)
5. **Dispositivos objetivo** (web, móvil, ambos, responsive)
6. **Requerimientos no funcionales** (performance, seguridad, disponibilidad)
7. **Stack tecnológico** (¿definido por el cliente o lo proponemos?)
8. **Nivel de UX/UI** (diseño propio, template, replicar existente)

### Paso 3: Descomponer en módulos y funcionalidades

Estructura recomendada:

```
Proyecto
├── Módulo 1: [Nombre]
│   ├── Historia 1.1: [Descripción]
│   ├── Historia 1.2: [Descripción]
│   └── Historia 1.3: [Descripción]
├── Módulo 2: [Nombre]
│   └── ...
└── Módulo N: [Nombre]
```

Cada historia debe tener:
- Descripción clara en formato "Como [rol], quiero [acción] para [beneficio]"
- Criterios de aceptación (al menos 2–3 criterios)
- Story Points asignados
- Dependencias identificadas

### Paso 4: Estimar cada historia

Para cada historia aplicar:

```
HH_base = SP × Horas_por_SP
HH_ajustada = HH_base × (1 - FAI_aplicable)
HH_final = HH_ajustada + HH_revision (mínimo 15% para revisión humana)
```

### Paso 5: Sumar y agregar buffers

```
Esfuerzo_neto = Suma de todas las HH_final
Buffer_riesgo = Esfuerzo_neto × Factor_riesgo
Esfuerzo_total = Esfuerzo_neto + Buffer_riesgo
```

**Factores de riesgo estándar:**

| Nivel de riesgo | Factor | Cuándo aplica |
|---|---|---|
| Bajo | 10% | Proyecto conocido, equipo experimentado, requisitos claros |
| Medio | 20% | Algunas integraciones nuevas, requisitos parcialmente claros |
| Alto | 30–40% | Tecnología nueva, muchas integraciones, cliente con muchos cambios |
| Crítico | 50% | Migración de sistemas legacy, regulación estricta (salud, finanzas) |

### Paso 6: Calcular duración y costo

```
Duración_semanas = Esfuerzo_total / (HH_semanales × Num_desarrolladores)
Costo = Esfuerzo_total × Tarifa_HH
```

---

## 5. Tipos de Proyecto y Características

### 5.1 MVP (Producto Mínimo Viable)

- **Objetivo:** Validar hipótesis de negocio con el menor esfuerzo
- **Alcance típico:** 2–4 módulos core, 1 rol de usuario, sin escalabilidad extrema
- **Rango típico:** 200–600 HH (ajustado con IA: 120–400 HH)
- **Duración típica:** 6–16 semanas con equipo de 2–3 personas
- **Advertencia:** No incluir "nice to have". Si el cliente pide más de lo necesario, documentarlo como Fase 2.

### 5.2 Sistema Web Corporativo (Back-office, ERP parcial, CRM)

- **Objetivo:** Digitalizar o automatizar procesos internos
- **Alcance típico:** 5–10 módulos, múltiples roles, reportes, integraciones
- **Rango típico:** 800–3000 HH (ajustado con IA: 500–2000 HH)
- **Duración típica:** 3–12 meses con equipo de 3–5 personas
- **Punto clave:** El modelado de datos y las reglas de negocio suelen ser la parte más compleja.

### 5.3 Aplicación Móvil

- **Objetivo:** App para usuarios finales (B2C o B2B)
- **Alcance típico:** 3–6 módulos, notificaciones push, integración con backend
- **Rango típico:** 400–1200 HH por plataforma (ajustado con IA: 280–800 HH)
- **Duración típica:** 2–6 meses
- **Consideración:** Si es multiplataforma (React Native / Flutter), añadir 20% para manejo de diferencias entre plataformas.

### 5.4 Integración / Middleware

- **Objetivo:** Conectar sistemas existentes
- **Rango típico:** 80–400 HH dependiendo del número y complejidad de los conectores
- **Punto crítico:** La documentación de las APIs externas impacta directamente en el esfuerzo. APIs mal documentadas = +30–50% de esfuerzo.

### 5.5 Proyecto con IA / Machine Learning

- **Objetivo:** Incorporar modelos de IA, procesamiento de lenguaje, visión, etc.
- **Fases adicionales:** Preparación de datos, entrenamiento/fine-tuning, evaluación
- **Rango típico de componente IA:** 160–600 HH adicionales sobre el sistema base
- **Riesgo:** Alto por naturaleza experimental. Siempre incluir buffer de 40%.

---

## 6. Catálogo de Funcionalidades Comunes (Referencia Rápida)

Estimaciones con apoyo de IA incluidas:

| Funcionalidad | HH Estimadas |
|---|---|
| Autenticación (login, registro, recuperación de contraseña) | 12–20 HH |
| Autenticación con OAuth (Google, Facebook, etc.) | 8–14 HH adicionales |
| Gestión de roles y permisos (RBAC) | 16–30 HH |
| CRUD básico (1 entidad, sin lógica compleja) | 4–8 HH |
| CRUD con validaciones y lógica de negocio | 10–20 HH |
| Módulo de notificaciones (email + in-app) | 16–28 HH |
| Notificaciones push (móvil) | 12–20 HH |
| Carga/descarga de archivos (S3 o similar) | 8–16 HH |
| Generación de reportes PDF | 12–24 HH |
| Dashboard con gráficas (hasta 5 KPIs) | 20–40 HH |
| Pasarela de pagos (Stripe, PayU, Wompi) | 24–40 HH |
| Chat en tiempo real (WebSocket) | 24–48 HH |
| Búsqueda full-text con filtros | 12–24 HH |
| API REST documentada (Swagger) | 6–12 HH adicionales |
| Multi-idioma (i18n, hasta 2 idiomas) | 16–28 HH |
| Diseño responsive (si no está incluido desde inicio) | +20–30% frontend |
| CI/CD pipeline básico | 8–16 HH |
| Configuración inicial de infraestructura cloud | 12–24 HH |
| Módulo de auditoría / trazabilidad | 16–28 HH |
| Importación masiva desde Excel/CSV | 12–24 HH |

---

## 7. Señales de Alerta en una Estimación

El agente debe identificar y escalar al equipo humano cuando detecte:

- ⚠️ **Requerimientos ambiguos:** Frases como "lo de siempre", "algo parecido a X", "que sea inteligente", sin especificación.
- ⚠️ **Integración con sistema legacy sin documentación:** Añadir mínimo 50% de buffer al módulo afectado.
- ⚠️ **Cambios de alcance frecuentes en el pasado del cliente:** Aumentar buffer de riesgo al nivel alto o crítico.
- ⚠️ **Requerimientos regulatorios no claros:** Salud (HIPAA, Res. 866), finanzas (PCI-DSS), datos (GDPR, Ley 1581 Colombia). Requieren análisis legal previo.
- ⚠️ **Solicitudes de "garantía de performance" sin definición:** Requiere pruebas de carga y arquitectura específica — no se incluye en estimación base.
- ⚠️ **Integraciones con APIs de terceros no documentadas:** Cotizar spike técnico por separado (8–16 HH) antes de estimar.
- ⚠️ **Estimación mayor a 1000 HH en primera conversación:** Solicitar taller de refinamiento con el cliente antes de emitir propuesta formal.

---

## 8. Plantilla de Salida de Estimación

Cuando el agente entregue una estimación, debe usar este formato:

```
## Estimación: [Nombre del Proyecto]
Fecha: [DD/MM/AAAA]
Preparado por: Agente de Estimación v[X]
Revisado por: [Pendiente / Nombre]

### Resumen Ejecutivo
- Esfuerzo neto estimado: XXX HH
- Buffer de riesgo ([nivel]): XXX HH
- **Esfuerzo total: XXX HH**
- Duración estimada: XX semanas (con equipo de X personas)
- Nivel de confianza: [Alto / Medio / Bajo]

### Supuestos Clave
1. [Supuesto 1]
2. [Supuesto 2]
3. ...

### Desglose por Módulo

| Módulo | Historias | HH Netas | HH c/Buffer |
|--------|-----------|----------|-------------|
| Módulo 1 | X | XX | XX |
| Módulo 2 | X | XX | XX |
| **Total** | X | XX | XX |

### Exclusiones (No incluido en esta estimación)
- [Exclusión 1]
- [Exclusión 2]

### Riesgos Identificados
| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|-------------|---------|-----------|
| [Riesgo 1] | Alta/Media/Baja | Alto/Medio/Bajo | [Acción] |

### Próximos Pasos Recomendados
1. [Acción inmediata]
2. [Acción siguiente]
```

---

## 9. Políticas y Acuerdos de Estimación

### 9.1 Vigencia de la estimación
- Una estimación tiene vigencia de **30 días calendario** desde su emisión.
- Cambios en requerimientos invalidan la estimación y requieren renegociación.

### 9.2 Tolerancia por tipo de estimación
| Tipo | Tolerancia | Cuándo usar |
|---|---|---|
| Estimación rough / ballpark | ±50% | Primera conversación, sin requerimientos detallados |
| Estimación de presupuesto | ±25% | Con requerimientos a nivel de módulos |
| Estimación de sprint | ±10% | Con historias detalladas y criterios de aceptación |

### 9.3 Cambios durante el proyecto (Change Requests)
- Todo cambio de alcance debe documentarse en un **Change Request (CR)**.
- Cambios menores (< 4 HH): se absorben si hay capacidad. Se documentan de todas formas.
- Cambios mayores (≥ 4 HH): requieren aprobación formal y ajuste de cronograma y costo.

### 9.4 Definición de "Terminado" (DoD - Definition of Done)
Una funcionalidad se considera estimada y entregada cuando:
- Código desarrollado y revisado (code review)
- Tests unitarios escritos (cobertura ≥ 70%)
- Pruebas funcionales pasadas por QA
- Código desplegado en ambiente de staging
- Documentación básica actualizada

---

## 10. Glosario

| Término | Definición |
|---|---|
| HH | Horas hombre — unidad base de esfuerzo |
| SP | Story Points — unidad relativa de complejidad |
| FAI | Factor de Aceleración por IA — reducción de esfuerzo por uso de herramientas IA |
| MVP | Minimum Viable Product — versión mínima funcional |
| CRUD | Create, Read, Update, Delete — operaciones básicas sobre datos |
| CR | Change Request — solicitud formal de cambio de alcance |
| DoD | Definition of Done — criterios que definen cuándo algo está terminado |
| Spike | Investigación técnica acotada para reducir incertidumbre |
| Buffer | Esfuerzo adicional reservado para riesgos e imprevistos |
| Boilerplate | Código repetitivo y estándar (estructura base, configuración) |
| RBAC | Role-Based Access Control — control de acceso basado en roles |

---

## 11. Notas para el Agente de Estimación

- **Siempre preguntar** si el cliente tiene preferencia de stack antes de estimar. Un stack desconocido para el equipo incrementa el esfuerzo en 20–40%.
- **Nunca estimar sin mínimo 3 requerimientos funcionales claros.** Si no existen, la respuesta correcta es: "Necesito más información para darte una estimación confiable."
- **Separar siempre** el esfuerzo de análisis/diseño del de desarrollo. Muchos clientes no contemplan estas fases y generan conflictos.
- **Recordar al usuario** que el costo de no hacer bien el análisis inicial se multiplica por 5–10x si se detectan errores en producción.
- **Cuando uses IA para generar código**, el tiempo de revisión y adaptación es real y debe estimarse. No asumir que el código generado va directamente a producción.
- **La estimación es un proceso iterativo.** Es normal refinar 2–3 veces antes de llegar a una propuesta formal.

---

*Este documento es de uso interno. Actualizar cuando cambien los estándares del equipo, las herramientas de IA disponibles o las tarifas de referencia.*
