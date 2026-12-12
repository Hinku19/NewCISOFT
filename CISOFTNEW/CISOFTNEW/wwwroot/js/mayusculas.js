// Recuadros con la clase "mayusculas": lo que se escribe o se pega se convierte a MAYÚSCULAS al
// momento (no solo se ve así: el valor real cambia), sin mover el cursor de lugar.
// Se escucha en fase de captura para cambiar el valor antes de que Blazor lo lea.
document.addEventListener("input", function (e) {
    var t = e.target;
    if (!t || !t.classList || !t.classList.contains("mayusculas")) return;
    if (t.tagName !== "INPUT" && t.tagName !== "TEXTAREA") return;

    var mayus = t.value.toLocaleUpperCase("es-MX");
    if (mayus === t.value) return;

    var inicio = t.selectionStart, fin = t.selectionEnd;
    t.value = mayus;
    if (inicio !== null) t.setSelectionRange(inicio, fin);
}, true);
