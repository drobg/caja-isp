# 07c — Corrección: el refresco de la cola reiniciaba el panel de atención

> En procesos de caja, el refresco automático de la cola de turnos borra el cliente buscado y sus contratos del panel de atención, y deshabilita Finalizar atención. El refresco solo debe actualizar la lista de la cola, sin tocar el turno en atención, el cliente cargado ni los diálogos abiertos.
