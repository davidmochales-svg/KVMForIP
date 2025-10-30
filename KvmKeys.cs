using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.WinForms;
using static System.Net.Mime.MediaTypeNames;
namespace KVMForIP
{
    public static class KvmKeys
    {
        /// <summary>
        /// Envía una única tecla (keyDown + keyUp) al KVM remoto.
        /// </summary>
        public static async Task Send(WebView2 webView, string key)
        {
            string js = $@"
                (function(){{
                    async function ensureWS(){{
                        if(window.__lastWS && window.__lastWS.readyState===1) return window.__lastWS;
                        if(window.__kb_ws && window.__kb_ws.readyState===1) return window.__kb_ws;
                        var ws=new WebSocket('wss://192.168.0.63/api/ws');
                        window.__kb_ws=ws;
                        await new Promise(res=>ws.addEventListener('open',res,{{once:true}}));
                        return ws;
                    }}
                    async function sendKey(key,down){{
                        var ws=await ensureWS();
                        if(!ws) return;
                        var enc=new TextEncoder().encode(key);
                        var buf=new Uint8Array(2+enc.length);
                        buf[0]=0x01;
                        buf[1]=down?1:0;
                        buf.set(enc,2);
                        ws.send(buf.buffer);
                    }}
                    (async()=>{{
                        await sendKey('{key}',true);
                        setTimeout(()=>sendKey('{key}',false),80);
                    }})();
                }})();
            ";
            await webView.ExecuteScriptAsync(js);
        }

        /// <summary>
        /// Envía una combinación de teclas (por ejemplo Ctrl+Esc o Alt+F4)
        /// </summary>
        public static async Task SendCombo(WebView2 webView, IEnumerable<(string key, bool down)> sequence, int delay = 60)
        {
            // Genera el JS que recorre la secuencia
            var steps = string.Join(",\n", System.Linq.Enumerable.Select(sequence, s =>
                $"{{key:'{s.key}', down:{s.down.ToString().ToLower()}}}"));

            string js = $@"
                (function(){{
                    async function ensureWS(){{
                        if(window.__lastWS && window.__lastWS.readyState===1) return window.__lastWS;
                        if(window.__kb_ws && window.__kb_ws.readyState===1) return window.__kb_ws;
                        var ws=new WebSocket('wss://192.168.0.63/api/ws');
                        window.__kb_ws=ws;
                        await new Promise(res=>ws.addEventListener('open',res,{{once:true}}));
                        return ws;
                    }}
                    async function sendKey(key,down){{
                        var ws=await ensureWS();
                        if(!ws) return;
                        var enc=new TextEncoder().encode(key);
                        var buf=new Uint8Array(2+enc.length);
                        buf[0]=0x01;
                        buf[1]=down?1:0;
                        buf.set(enc,2);
                        ws.send(buf.buffer);
                    }}
                    (async()=>{{
                        const seq=[{steps}];
                        for(const step of seq){{
                            await sendKey(step.key,step.down);
                            await new Promise(r=>setTimeout(r,{delay}));
                        }}
                    }})();
                }})();
            ";
            await webView.ExecuteScriptAsync(js);
        }


        public static async Task SendText(WebView2 webView, string text, int delay = 50)
        {
            if (webView == null || webView.CoreWebView2 == null) return;

            // Escapar el texto para meterlo en JS literalmente
            string escaped = (text ?? string.Empty)
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n");

            // JS verbatim SIN interpolación; usamos marcadores {TEXT} y {DELAY}
            string js = @"
(function(){
  async function ensureWS(){
    if(window.__lastWS && window.__lastWS.readyState===1) return window.__lastWS;
    if(window.__kb_ws   && window.__kb_ws.readyState===1) return window.__kb_ws;
    var ws = new WebSocket('wss://192.168.0.63/api/ws');
    window.__kb_ws = ws;
    await new Promise(function(res){ ws.addEventListener('open', res, {once:true}); });
    return ws;
  }
  async function sendKey(key, down){
    var ws = await ensureWS();
    if(!ws) return;
    var enc = new TextEncoder().encode(key);
    var buf = new Uint8Array(2 + enc.length);
    buf[0] = 0x01;            // tipo: key
    buf[1] = down ? 1 : 0;    // 1=down, 0=up
    buf.set(enc, 2);
    ws.send(buf.buffer);
  }
  (async function(){
    var map = {
      ' ':  'Space',
      '\n': 'Enter',
      '\r': null,
      '\t': 'Tab'
    };
    var txt = ""{TEXT}"";
    for (var i=0; i<txt.length; i++){
      var ch = txt[i];
      var key = null;
      if (map.hasOwnProperty(ch) && map[ch]) {
        key = map[ch];
      } else if (/^[a-z]$/i.test(ch)) {
        key = 'Key' + ch.toUpperCase();
      } else if (/^[0-9]$/.test(ch)) {
        key = 'Digit' + ch;
      } else {
        switch(ch){
          case ',':  key='Comma'; break;
          case '.':  key='Period'; break;
          case '-':  key='Minus'; break;
          case '=':  key='Equal'; break;
          case ';':  key='Semicolon'; break;
          case ':':  key='Semicolon'; break; // mismo físico
          case '/':  key='Slash'; break;
          case '\\\\': key='Backslash'; break;
          case '[':  key='BracketLeft'; break;
          case ']':  key='BracketRight'; break;
          case '\'': key='Quote'; break;
          default: key = null;
        }
      }
      if (key){
        await sendKey(key, true);
        await new Promise(function(r){ setTimeout(r, {DELAY}); });
        await sendKey(key, false);
        await new Promise(function(r){ setTimeout(r, {DELAY}); });
      }
    }
  })();
})();
";

            js = js.Replace("{TEXT}", escaped)
                   .Replace("{DELAY}", delay.ToString());

            await webView.ExecuteScriptAsync(js);
        }
    }
}