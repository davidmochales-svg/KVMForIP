using Microsoft.Web.WebView2.Core;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace KVMForIP
{
    public partial class Form1 : Form
    {

        public Form1()
        {
            InitializeComponent();
        }

        private async void Form1_Load(object sender, EventArgs e)
        {

            // 1) Crea entorno con carpeta persistente (perfil)
            string userDataFolder = Path.Combine(Application.UserAppDataPath, "WebView2Profile");
            var env = await CoreWebView2Environment.CreateAsync(null, userDataFolder);

            // 2) Inicializa WebView2 con ese entorno
            await webView21.EnsureCoreWebView2Async(env);

            // 3) Ajustes de autofill / password
            webView21.CoreWebView2.Settings.IsGeneralAutofillEnabled = true;
            webView21.CoreWebView2.Settings.IsPasswordAutosaveEnabled = true;
            webView21.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = true;

            // 4) Manejo certificado (tu código)
            webView21.CoreWebView2.ServerCertificateErrorDetected += (s, args) =>
            {
                var uri = new Uri(args.RequestUri);
                args.Action = (uri.Host == "192.168.0.63") ?
                    CoreWebView2ServerCertificateErrorAction.AlwaysAllow :
                    CoreWebView2ServerCertificateErrorAction.Cancel;
            };

            webView21.CoreWebView2.Navigate("https://" + toolStripTextBox1.Text + "/#/");


        }

        /*
                private async void button2_Click(object sender, EventArgs e)
                {
                    await KvmKeys.Send(webView21, "MetaLeft");
                    /*
                    // Enviar tecla Windows (MetaLeft) al KVM por WebSocket binario
                    // 0x01 = tipo key, byte2 = 1 (down) / 0 (up), resto = "MetaLeft" en ASCII
                    string js = @"
        (function(){
          // Define helpers una sola vez
          if (!window.__kvmSendInstalled) {
            window.__kvmSendInstalled = true;

            // Reutiliza un WS existente (capturado) o abre uno nuevo a /api/ws
            window.__kvmEnsureWS = function(){
              return new Promise(function(resolve){
                try {
                  // Si ya hay un WS capturado por la página y está OPEN, úsalo
                  if (window.__lastWS && window.__lastWS.readyState === 1) return resolve(window.__lastWS);

                  // Si ya creamos uno propio y está OPEN, úsalo
                  if (window.__kb_ws && window.__kb_ws.readyState === 1) return resolve(window.__kb_ws);

                  // Abre uno nuevo (misma sesión/cookies del WebView2)
                  var ws = new WebSocket('wss://192.168.0.63/api/ws');
                  window.__kb_ws = ws;
                  ws.addEventListener('open', function(){ resolve(ws); }, { once:true });
                  ws.addEventListener('error', function(){ resolve(null); }, { once:true });
                } catch(e) { resolve(null); }
              });
            };

            // Envía una tecla en binario: [0x01][down/up][ASCII key]
            window.__kvmSendBinKey = async function(key, down){
              var ws = await window.__kvmEnsureWS();
              if (!ws || ws.readyState !== 1) { console.warn('WS no disponible'); return false; }
              var enc = new TextEncoder().encode(key);
              var buf = new Uint8Array(2 + enc.length);
              buf[0] = 0x01;           // tipo: key
              buf[1] = down ? 1 : 0;   // 1 = down, 0 = up
              buf.set(enc, 2);
              ws.send(buf.buffer);
              return true;
            };
          }

          // Disparo Win (MetaLeft) down + up
          (async function(){
            await window.__kvmSendBinKey('MetaLeft', true);
            setTimeout(function(){ window.__kvmSendBinKey('MetaLeft', false); }, 80);
          })();
        })();
        ";
                    await webView21.ExecuteScriptAsync(js);
                }
        */
        private async void button3_Click(object sender, EventArgs e)
        {

            await KvmKeys.SendCombo(webView21, new[]
            {
    ("ControlLeft", true),
    ("ShiftLeft",   true),
    ("Escape",      true),
    ("Escape",      false),
    ("ShiftLeft",   false),
    ("ControlLeft", false)
});
            /*
            // Envía Ctrl + Esc al KVM (abre menú inicio)
            string js = @"
(function(){
  // Si los helpers aún no están definidos (por si no pulsaste el otro botón antes)
  if (!window.__kvmSendInstalled) {
    window.__kvmSendInstalled = true;

    window.__kvmEnsureWS = function(){
      return new Promise(function(resolve){
        try {
          if (window.__lastWS && window.__lastWS.readyState === 1) return resolve(window.__lastWS);
          if (window.__kb_ws && window.__kb_ws.readyState === 1) return resolve(window.__kb_ws);
          var ws = new WebSocket('wss://192.168.0.63/api/ws');
          window.__kb_ws = ws;
          ws.addEventListener('open', () => resolve(ws), { once:true });
          ws.addEventListener('error', () => resolve(null), { once:true });
        } catch(e){ resolve(null); }
      });
    };

    window.__kvmSendBinKey = async function(key, down){
      var ws = await window.__kvmEnsureWS();
      if (!ws || ws.readyState !== 1) { console.warn('WS no disponible'); return false; }
      var enc = new TextEncoder().encode(key);
      var buf = new Uint8Array(2 + enc.length);
      buf[0] = 0x01;
      buf[1] = down ? 1 : 0;
      buf.set(enc, 2);
      ws.send(buf.buffer);
      return true;
    };
  }

  // Ejecuta Ctrl + Esc (down / up en orden)
  (async function(){
    await window.__kvmSendBinKey('ControlLeft', true);
    await new Promise(r => setTimeout(r, 40));
    await window.__kvmSendBinKey('Escape', true);
    await new Promise(r => setTimeout(r, 60));
    await window.__kvmSendBinKey('Escape', false);
    await new Promise(r => setTimeout(r, 40));
    await window.__kvmSendBinKey('ControlLeft', false);
  })();
})();
";
            await webView21.ExecuteScriptAsync(js);*/
        }



        private KeyboardBlocker _kb;


        private async void SendCtrlEscToRemote()
        {
            if (webView21?.CoreWebView2 == null) return;

            string js = @"
(function(){
  if (!window.__kvmSendInstalled) {
    window.__kvmSendInstalled = true;

    window.__kvmEnsureWS = function(){
      return new Promise(function(resolve){
        try {
          if (window.__lastWS && window.__lastWS.readyState === 1) return resolve(window.__lastWS);
          if (window.__kb_ws && window.__kb_ws.readyState === 1)   return resolve(window.__kb_ws);
          var ws = new WebSocket('wss://192.168.0.63/api/ws');
          window.__kb_ws = ws;
          ws.addEventListener('open', () => resolve(ws), { once:true });
          ws.addEventListener('error', () => resolve(null), { once:true });
        } catch(e){ resolve(null); }
      });
    };

    window.__kvmSendBinKey = async function(key, down){
      var ws = await window.__kvmEnsureWS();
      if (!ws || ws.readyState !== 1) { console.warn('WS no disponible'); return false; }
      var enc = new TextEncoder().encode(key);
      var buf = new Uint8Array(2 + enc.length);
      buf[0] = 0x01;           // tipo key
      buf[1] = down ? 1 : 0;   // down/up
      buf.set(enc, 2);
      ws.send(buf.buffer);
      return true;
    };
  }

  (async function(){
    await window.__kvmSendBinKey('ControlLeft', true);
    await new Promise(r => setTimeout(r, 40));
    await window.__kvmSendBinKey('Escape', true);
    await new Promise(r => setTimeout(r, 60));
    await window.__kvmSendBinKey('Escape', false);
    await new Promise(r => setTimeout(r, 40));
    await window.__kvmSendBinKey('ControlLeft', false);
  })();
})();
";
            await webView21.ExecuteScriptAsync(js);
        }

        private void Form1_FormClosed(object sender, FormClosedEventArgs e)
        {
            _kb?.Dispose();
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int value = 0;
            // DWMWA_USE_IMMERSIVE_DARK_MODE = 20 (opcional)
            DwmSetWindowAttribute(this.Handle, 20, ref value, sizeof(int));
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;



        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;

                // Quita WS_CAPTION (barra completa con título)
                cp.Style &= ~0x00C00000;

                // Añade WS_BORDER (borde fino visible)
                cp.Style |= 0x00800000;

                // (Opcional) Añade WS_MINIMIZEBOX y WS_MAXIMIZEBOX para poder usar esos botones
                cp.Style |= 0x00020000; // WS_MINIMIZEBOX
                cp.Style |= 0x00010000; // WS_MAXIMIZEBOX

                // (Opcional) Permite mover la ventana por el borde fino
                cp.Style |= 0x00040000; // WS_SIZEBOX

                return cp;
            }
        }
        private void Form1_Shown(object sender, EventArgs e)
        {
            _kb = new KeyboardBlocker(async (combo) =>
            {
                if (!this.IsHandleCreated || webView21?.CoreWebView2 == null) return;

                switch (combo)
                {
                    case "CtrlEsc":
                        await KvmKeys.SendCombo(webView21, new[]
                        {
                ("ControlLeft", true),
                ("Escape", true),
                ("Escape", false),
                ("ControlLeft", false)
            });
                        break;
                    case "AltF11":
                        toolStrip1.Visible = !toolStrip1.Visible;
                        break;
                    case "AltTab":
                        await KvmKeys.SendCombo(webView21, new[]
                        {
                            ("AltLeft", true),
                            ("Tab", true),
                            ("Tab", false)
                          });
                        break;
                   /* case "AltRelease": // opcional si luego quieres liberarlo manualmente
                        await KvmKeys.SendCombo(webView21, new[]
                        {
                            ("AltLeft", false)
                        });
                        break;*/
                    case "WinTab":
                        await KvmKeys.SendCombo(webView21, new[]
                        {
                ("MetaLeft", true),
                ("Tab", true),
                ("Tab", false),
                ("MetaLeft", false)
            });
                        break;
                }
            })
            
            {
                MainWindowHandle = this.Handle
            };
            //_kb = new KeyboardBlocker(() =>
            //{
            //    // Venimos desde el hilo del hook → vuelve al hilo UI
            //    if (this.IsHandleCreated)
            //        this.BeginInvoke(new Action(() => SendCtrlEscToRemote()));
            //})
            //{
            //    MainWindowHandle = this.Handle
            //};
            //webView21.Focus();
        }



        private void toolStripButton1_Click(object sender, EventArgs e)
        {
            webView21.CoreWebView2.Navigate("https://" + toolStripTextBox1.Text + "/#/");
        }

        private async void toolStripButton2_Click(object sender, EventArgs e)
        {
            await KvmKeys.SendCombo(webView21, new[]
            {
                ("ControlLeft", true),
                ("ShiftLeft",   true),
                ("Escape",      true),
                ("Escape",      false),
                ("ShiftLeft",   false),
                ("ControlLeft", false)
            });
        }

        private async void toolStripButton3_Click(object sender, EventArgs e)
        {
            await KvmKeys.SendCombo(webView21, new[]
            {
                ("ControlLeft", true),
                ("AltLeft",     true),
                ("Delete",      true),
                ("Delete",      false),
                ("AltLeft",     false),
                ("ControlLeft", false)
            });
        }

        private async void toolStripButton4_Click(object sender, EventArgs e)
        {
            await KvmKeys.SendCombo(webView21, new[]
            {
                ("MetaLeft", true),
                ("KeyR",    true),
                ("KeyR",    false),
                ("MetaLeft", false)
            });
        }

        private async void toolStripButton5_Click(object sender, EventArgs e)
        {
            await KvmKeys.SendText(webView21, "dir\r\ntree\r\n");
        }

        private async void toolStripButton6_Click(object sender, EventArgs e)
        {
            await KvmKeys.SendCombo(webView21, new[]
           {
                ("MetaLeft", true),
                ("KeyX",    true),
                ("KeyX",    false),
                ("MetaLeft", false)
            });
        }

        private void toolStripButton7_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
    "GL.iNet KVM App  version 1.0\n(C) 2025  David Mochales Gordo",
    "Acerca de",
    MessageBoxButtons.OK,
    MessageBoxIcon.Information
);
        }

        private async void toolStripButton8_Click(object sender, EventArgs e)
        {
            await KvmKeys.SendCombo(webView21, new[]
            {
                ("AltLeft", true),
                ("Tab",   true),
                ("Tab",      false)
            });
        }

        private void toolStrip1_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
        }

        private void toolStripButton11_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void toolStripButton9_Click(object sender, EventArgs e)
        {
            //maximizar o restaurar
            if (this.WindowState == FormWindowState.Maximized)
            {
                this.WindowState = FormWindowState.Normal;
            }
            else
            {
                this.WindowState = FormWindowState.Maximized;
            }
        }

        private void toolStripButton10_Click(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Minimized;
        }

        private void toolStrip1_DoubleClick(object sender, EventArgs e)
        {
            //maximizar o restaurar
            if (this.WindowState == FormWindowState.Maximized)
            {
                this.WindowState = FormWindowState.Normal;
            }
            else
            {
                this.WindowState = FormWindowState.Maximized;
            }
        }
    }
}