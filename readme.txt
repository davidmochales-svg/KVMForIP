Autor: David Mochales Gordo
Framework: .NET Framework 4.8
Fecha: Octubre 2025
Plataforma: Windows 10/11
Licencia: Uso interno / desarrollo técnico

💡 Descripción general
GL.iNet KVM App es una aplicación ligera y elegante diseñada para controlar consolas KVM over IP (como los GL.iNet KVM, PiKVM, o dispositivos similares) desde un entorno Windows nativo,
reproduciendo fielmente la experiencia de escritorio remoto — pero con la estética, eficiencia y alma del Amiga Workbench 3.9.
Su diseño combina la interfaz moderna de WebView2 con una barra de herramientas retro-pixelada, optimizada para el trabajo diario de desarrolladores, técnicos y administradores de sistemas.

⚙️ Características principales

✅ Motor WebView2 persistente
Carga la interfaz HTTPS del KVM con perfil de usuario dedicado y manejo automático de certificados locales.

✅ Control de teclado remoto completo
Envío de secuencias de teclas individuales y combinaciones (Ctrl+Alt+Del, Win+R, Ctrl+Shift+Esc, etc.).
Redirección de atajos del sistema (Ctrl+Esc, Alt+Tab, Win+Tab) hacia el KVM remoto sin afectar al host local.
Soporte para envío de texto automatizado y secuencias de comandos.

✅ Bloqueo inteligente de atajos locales
Implementa un hook global (KeyboardBlocker) que captura combinaciones críticas (Ctrl+Esc, Alt+Tab, Win+Tab) solo cuando la ventana está activa, garantizando una experiencia inmersiva.

✅ Interfaz compacta y adaptable
ToolStrip con iconos estilo AmigaOS 3.9, diseño pixel-art.
Toggle visual (Alt+F11) para mostrar/ocultar la barra superior.
Borde fino sin marco estándar, con soporte de arrastre y maximización.

✅ Comandos rápidos integrados
Refrescar interfaz
Administrador de tareas remoto
Vista de ventanas
Ctrl+Alt+Supr
Ejecutar (Win+R)
Enviar scripts o comandos predefinidos
Ayuda / información de versión

🎨 Iconografía y diseño visual
Iconos principales diseñados al estilo Amiga Workbench 3.9 (GlowIcons/MagicWB).
Icono principal de la aplicación: 🖥️ Globe Terminal Amiga, un monitor gris pixelado con pantalla azul y globo terráqueo.
Tema adaptable claro/oscuro mediante atributos DWM.

🧩 Estructura técnica
Archivo	Descripción
Form1.cs	Ventana principal, lógica de UI, WebView2 y eventos de toolbar.
KeyboardBlocker.cs	Hook global de teclado, bloqueo selectivo y reenvío de atajos.
KvmKeys.cs	Envío de combinaciones y texto por WebSocket binario al KVM.
Program.cs	Punto de entrada principal (STAThread).
Form1.Designer.cs	Componentes visuales de WinForms.

🏁 Estado del proyecto

🟢 Versión 1.0 – Build Final
La aplicación es totalmente funcional y estable en entorno Windows 10/11 (x64).
Soporta conexión directa a dispositivos KVM GL.iNet a través de wss://<IP>/api/ws.
Interfaz responsive y sin dependencias externas más allá de WebView2 Runtime.

🧠 Créditos y agradecimientos
Proyecto conceptualizado y desarrollado por David Mochales Gordo,
con inspiración en la estética AmigaOS 3.9 y la arquitectura ligera de los sistemas Workbench.