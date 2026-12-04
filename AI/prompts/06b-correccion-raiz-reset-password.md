# 06b — Corrección: redirección de la raíz y enlace de recuperación sin token

> La raíz http://localhost:4200/ queda en blanco con o sin sesión: debe redirigir a /home si hay sesión y a /login si no. Y /reset-password sin token muestra el formulario; debe indicar que el enlace no es válido y ofrecer solicitar uno nuevo
