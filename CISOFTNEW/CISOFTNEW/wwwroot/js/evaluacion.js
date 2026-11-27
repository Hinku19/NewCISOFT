// Teclado y pegado de la hoja de evaluación (Pantallas/Evaluacion.razor).
// Las celdas son <input class="celda" data-fila="0" data-col="0">. Cada celda se guarda sola al
// salir de ella (evento change de Blazor); aquí solo se mueve el foco como en Excel y se reparte
// lo que se pega desde Excel (varias filas/columnas separadas por tabuladores y saltos de línea).
window.evaluacion = {
    iniciar: function (contenedor, dotnet) {
        if (!contenedor || contenedor.dataset.listo) return;
        contenedor.dataset.listo = "1";

        function celda(fila, col) {
            return contenedor.querySelector('input.celda[data-fila="' + fila + '"][data-col="' + col + '"]');
        }

        function mover(actual, dFila, dCol) {
            var destino = celda(
                parseInt(actual.dataset.fila, 10) + dFila,
                parseInt(actual.dataset.col, 10) + dCol);

            if (destino) {
                destino.focus();
                return true;
            }
            return false;
        }

        // Al entrar a una celda se selecciona su contenido: escribir reemplaza el valor.
        // Se recuerda el valor original para que Escape lo regrese.
        contenedor.addEventListener("focusin", function (e) {
            if (!e.target.matches("input.celda")) return;
            e.target.dataset.original = e.target.value;
            e.target.select();
        });

        contenedor.addEventListener("keydown", function (e) {
            var t = e.target;
            if (!t.matches("input.celda")) return;

            var inicio = t.selectionStart, fin = t.selectionEnd, largo = t.value.length;
            var todoSeleccionado = inicio === 0 && fin === largo;

            switch (e.key) {
                case "Enter":
                    // Enter baja, Shift + Enter sube (como en Excel)
                    e.preventDefault();
                    if (!mover(t, e.shiftKey ? -1 : 1, 0)) t.blur();
                    break;
                case "ArrowDown":
                    e.preventDefault();
                    mover(t, 1, 0);
                    break;
                case "ArrowUp":
                    e.preventDefault();
                    mover(t, -1, 0);
                    break;
                case "ArrowLeft":
                    // Solo cambia de celda si el cursor ya está al inicio
                    if (todoSeleccionado || (inicio === 0 && fin === 0)) {
                        if (mover(t, 0, -1)) e.preventDefault();
                    }
                    break;
                case "ArrowRight":
                    if (todoSeleccionado || (inicio === largo && fin === largo)) {
                        if (mover(t, 0, 1)) e.preventDefault();
                    }
                    break;
                case "Escape":
                    // Regresa al valor que tenía la celda al entrar
                    t.value = t.dataset.original || "";
                    t.select();
                    break;
            }
        });

        contenedor.addEventListener("paste", function (e) {
            var t = e.target;
            if (!t.matches("input.celda")) return;

            var texto = (e.clipboardData || window.clipboardData).getData("text");
            if (!texto) return;

            // Un solo valor: se pega normal dentro de la celda
            if (texto.indexOf("\t") < 0 && texto.replace(/\r?\n$/, "").indexOf("\n") < 0) return;

            e.preventDefault();

            var filas = texto.replace(/\r/g, "").split("\n");
            if (filas.length > 0 && filas[filas.length - 1] === "") filas.pop();

            var valores = filas.map(function (f) { return f.split("\t"); });

            dotnet.invokeMethodAsync(
                "Pegar",
                parseInt(t.dataset.fila, 10),
                parseInt(t.dataset.col, 10),
                valores);
        });
    }
};
