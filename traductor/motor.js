// Puente entre c00lgui (Nucleo\TraductorMotor.cs) y el obrero: un encargo {id, de, textos} -> {id, textos} o {id, error}
const obrero = new Worker('obrero.js');
obrero.onmessage = e => chrome.webview.postMessage(e.data);
obrero.onerror = e => chrome.webview.postMessage({ id: 0, error: String(e.message || e) });
chrome.webview.addEventListener('message', e => obrero.postMessage(e.data));
chrome.webview.postMessage({ id: 0, listo: true });
