---
name: checkpoint
description: Cierra una fase del proyecto caja-isp - compila y prueba backend/frontend, registra el prompt recibido, marca el checklist de requisitos, actualiza la bitácora y hace commit (y push si hay remote). Usar al terminar cada fase o cuando el usuario diga "checkpoint", "cierra la fase" o "haz commit".
---

# Checkpoint de fase

Ejecuta en orden. Si un paso falla, arréglalo antes de seguir (máx. 3 intentos; si persiste, documéntalo en "Pendientes" y continúa).

1. **Compilar y probar** lo que exista:
   - Si existe `Backend/CajaIsp.sln`: `dotnet build Backend/CajaIsp.sln -warnaserror:false` y `dotnet test Backend/CajaIsp.sln --no-build`.
   - Si existe `Frontend/package.json`: `cd Frontend && npx ng build --configuration development`.
   - Si la fase tocó endpoints y la API puede levantarse (SQL Server en Docker disponible), haz un smoke test con `curl` de 1–2 endpoints nuevos (login + uno de la fase).
2. **Registrar el prompt**: guarda en `AI/prompts/NN-<fase>.md` el texto **literal** del prompt que el desarrollador te dio para esta fase (sin resumir ni corregir). Si durante la fase te pidió correcciones, guárdalas en orden como `AI/prompts/NNb-correccion-<tema>.md`, `NNc-...`, también literales.
3. **Checklist**: en `AI/REQUISITOS.md` marca `[x]` solo lo implementado **y verificado** en esta fase. No marques lo "casi listo".
4. **Bitácora** `AI/BITACORA.md`: actualiza la fila de la fase (estado `hecho`/`parcial`, hash corto del commit tras hacerlo, notas de 1 línea). **No** llenes la columna "Revisión": es del desarrollador. Agrega en "Decisiones" las ambigüedades resueltas y en "Pendientes" lo que quedó sin hacer.
5. **Secretos**: verifica que no se commiteen `.env`, claves reales, `bin/`, `obj/`, `node_modules/`, `dist/`, `logs/` (revisa `.gitignore`).
6. **Commit**: `git add -A && git commit -m "<tipo>(<ámbito>): <resumen en español>"` — un commit por fase como mínimo; si la fase fue grande, varios commits temáticos.
7. **Push**: si `git remote` tiene `origin`, `git push`. Si no, avísale al usuario.
8. **Reporte** al usuario (máx. 10 líneas): qué quedó hecho, qué se verificó y cómo, pendientes, y cuál es el siguiente prompt.
